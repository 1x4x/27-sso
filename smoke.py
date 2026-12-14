"""Run after dotnet build. Simulate browser cookie forwarding over loopback."""
import http.client, os, re, secrets, subprocess, tempfile, time, urllib.parse

with tempfile.TemporaryDirectory() as keys:
    password = secrets.token_urlsafe()
    env = dict(os.environ, Logging__EventLog__LogLevel__Default="None", ASPNETCORE_ENVIRONMENT="Development", Sso__Keys=keys,
               Sso__Domain="example.test", Sso__Portal="https://portal.example.test/",
               Sso__Reports="https://reports.example.test/")
    processes = []
    def request(port, cookie="", data=None, path="/"):
        conn = http.client.HTTPConnection("127.0.0.1", port, timeout=5)
        conn.request("GET" if data is None else "POST", path,
                     None if data is None else urllib.parse.urlencode(data),
                     {"Cookie": cookie, "Content-Type": "application/x-www-form-urlencoded"})
        res = conn.getresponse()
        body = res.read().decode()
        conn.close()
        return res, body

    def token(body):
        return re.search('name="__RequestVerificationToken"[^>]*value="([^"]+)"', body)[1]

    try:
        for port, app in enumerate(["Portal", "Reports"], 17101):
            settings = env.copy()
            if app == "Portal":
                settings["DemoPassword"] = password
            processes.append(subprocess.Popen(
                ["dotnet", f"{app}/bin/Debug/net10.0/{app}.dll", "--urls", f"http://127.0.0.1:{port}"],
                env=settings))
            for attempt in range(60):
                if processes[-1].poll() is not None:
                    raise RuntimeError("App stopped")
                try:
                    request(port)
                    break
                except ConnectionRefusedError:
                    time.sleep(.1)
        res, _ = request(17102)
        assert res.status == 302 and res.getheader("Location") == env["Sso__Portal"]
        res, page = request(17101)
        csrf = res.getheader("Set-Cookie").split(";")[0]
        form = dict(__RequestVerificationToken=token(page), password="wrong", remember="true")
        assert "Invalid password" in request(17101, csrf, form)[1]
        form["password"] = password
        res, _ = request(17101, csrf, form)
        assert res.status == 302 and res.getheader("Location") == env["Sso__Reports"]
        header = res.getheader("Set-Cookie")
        assert all(x in header.lower() for x in ["domain=example.test","secure","httponly","expires=","samesite=lax","path=/"])
        auth = header.split(";")[0]
        assert "Signed in as Demo" in request(17102, auth)[1]
        assert request(17102, auth + "bad")[0].status == 302
        cookies = csrf + "; " + auth
        page = request(17101, cookies)[1]
        res, _ = request(17101, cookies, dict(__RequestVerificationToken=token(page)), "/?handler=Logout")
        assert "1970" in res.getheader("Set-Cookie")
        assert request(17102)[0].status == 302
        print("SSO smoke test passed")
    finally:
        for process in processes:
            process.terminate()
            process.wait()

