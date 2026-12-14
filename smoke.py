"""Run after dotnet build. Simulate browser cookie forwarding over loopback."""
import http.client, os, re, secrets, subprocess, tempfile, time, urllib.parse

with tempfile.TemporaryDirectory() as keys:
    password = secrets.token_urlsafe() + "Aa1!"
    env = dict(os.environ, Logging__EventLog__LogLevel__Default="None", ASPNETCORE_ENVIRONMENT="Development", Sso__Keys=keys,
               Sso__Sqlite="true", ConnectionStrings__Accounts=f"Data Source={keys}/test.db;Pooling=False",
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
        subprocess.run(["dotnet", "Portal/bin/Debug/net10.0/Portal.dll", "--initialize"],
                       env=dict(env, BootstrapPassword=password), check=True)
        for port, app in enumerate(["Portal", "Reports"], 17101):
            settings = env.copy()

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
        form = dict(__RequestVerificationToken=token(page), username="admin", password="wrong", remember="true")
        assert "Sign-in failed" in request(17101, csrf, form)[1]
        form["password"] = password
        res, _ = request(17101, csrf, form)
        assert res.status == 302 and res.getheader("Location") == env["Sso__Reports"]
        header = res.getheader("Set-Cookie")
        assert all(x in header.lower() for x in ["domain=example.test","secure","httponly","expires=","samesite=lax","path=/"])
        auth = header.split(";")[0]
        assert "Signed in as admin" in request(17102, auth)[1]
        assert request(17102, auth + "bad")[0].status == 302
        cookies = csrf + "; " + auth
        res, page = request(17101)
        new_csrf = res.getheader("Set-Cookie").split(";")[0]
        res, _ = request(17101, new_csrf, dict(__RequestVerificationToken=token(page),
                          username="alice", password=password), "/?handler=Register")
        alice = res.getheader("Set-Cookie").split(";")[0]
        assert "Signed in as alice" in request(17102, alice)[1]
        assert request(17101, alice, path="/Roles")[0].status == 403
        assert request(17102, alice, path="/Private")[0].status == 403
        for grant, expected in [("true", 200), ("false", 403)]:
            page = request(17101, cookies, path="/Roles?username=alice")[1]
            uid = re.search('name="id" value="([^"]+)"', page)[1]
            res, _ = request(17101, cookies, dict(__RequestVerificationToken=token(page),
                              id=uid, role="Reporter", grant=grant), "/Roles")
            assert res.status == 302
            assert request(17102, alice, path="/Private")[0].status == expected
        page = request(17101, cookies)[1]
        res, _ = request(17101, cookies, dict(__RequestVerificationToken=token(page)), "/?handler=Logout")
        assert "1970" in res.getheader("Set-Cookie")
        assert request(17102)[0].status == 302
        print("SSO smoke test passed")
    finally:
        for process in processes:
            process.terminate()
            process.wait()
