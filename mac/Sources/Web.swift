import AppKit
import WebKit

/// Serves the web interface from the app bundle under griffouille://app/, because module scripts cannot load from file:// pages.
private final class UIScheme: NSObject, WKURLSchemeHandler {
    static let root = Bundle.main.resourceURL!.appendingPathComponent("ui")
    func webView(_ w: WKWebView, start task: WKURLSchemeTask) {
        guard let url = task.request.url else { task.didFailWithError(URLError(.badURL)); return }
        var path = url.path; if path.isEmpty || path == "/" { path = "/index.html" }
        let file = Self.root.appendingPathComponent(path).standardizedFileURL
        guard file.path.hasPrefix(Self.root.standardizedFileURL.path), let data = try? Data(contentsOf: file) else {
            task.didReceive(HTTPURLResponse(url: url, statusCode: 404, httpVersion: nil, headerFields: nil)!); task.didReceive(Data()); task.didFinish(); return
        }
        let types = ["html": "text/html", "js": "text/javascript", "mjs": "text/javascript", "css": "text/css", "svg": "image/svg+xml", "png": "image/png", "json": "application/json", "woff2": "font/woff2", "woff": "font/woff", "ico": "image/x-icon"]
        let h = ["Content-Type": (types[file.pathExtension.lowercased()] ?? "application/octet-stream") + "; charset=utf-8", "Content-Length": "\(data.count)", "Access-Control-Allow-Origin": "*"]
        task.didReceive(HTTPURLResponse(url: url, statusCode: 200, httpVersion: "HTTP/1.1", headerFields: h)!); task.didReceive(data); task.didFinish()
    }
    func webView(_ w: WKWebView, stop task: WKURLSchemeTask) {}
}

/// Lets the page talk to the app with the same `chrome.webview` calls it uses on Windows.
private let shim = """
(function(){var ls=[];window.chrome=window.chrome||{};window.chrome.webview={
 postMessage:function(m){window.webkit.messageHandlers.griff.postMessage(m)},
 addEventListener:function(t,f){if(t==='message')ls.push(f)}};
 window.__griff=function(s){for(var i=0;i<ls.length;i++)ls[i]({data:s})}})();
"""

/// The settings window. The interface is the same web app as on Windows (React), shown in a WKWebView.
/// The character is drawn here: every frame is sent to the page as a small picture.
final class WebStudio: NSObject, WKScriptMessageHandler, WKNavigationDelegate {
    static var available: Bool { FileManager.default.fileExists(atPath: UIScheme.root.appendingPathComponent("index.html").path) }
    let window: NSWindow
    private let model: Model, web: WKWebView, toggleYarn: () -> Void, hasYarn: () -> Bool
    private let anim = Animator()
    private var act = Act.idle, bones = false, ready = false, timer: Timer?, last = Date(), canvasBusy = false
    private var thumbs: [String: String] = [:]
    private var history: [Style] = [], histId = "", histKey: Style?, histAt = Date.distantPast, restoring = false
    var onClose: (() -> Void)?

    init(_ model: Model, toggleYarn: @escaping () -> Void, hasYarn: @escaping () -> Bool) {
        self.model = model; self.toggleYarn = toggleYarn; self.hasYarn = hasYarn
        let conf = WKWebViewConfiguration()
        conf.setURLSchemeHandler(UIScheme(), forURLScheme: "griffouille")
        conf.userContentController.addUserScript(WKUserScript(source: shim, injectionTime: .atDocumentStart, forMainFrameOnly: true))
        web = WKWebView(frame: .zero, configuration: conf)
        window = NSWindow(contentRect: CGRect(x: 0, y: 0, width: 1180, height: 860), styleMask: [.titled, .closable, .miniaturizable, .resizable], backing: .buffered, defer: false)
        super.init()
        conf.userContentController.add(self, name: "griff")
        web.navigationDelegate = self; web.setValue(false, forKey: "drawsBackground")
        window.title = "Griffouille"; window.contentView = web; window.minSize = CGSize(width: 1060, height: 720); window.isReleasedWhenClosed = false; window.center()
        chrome(); track(model.current)
        model.onChange = { [weak self] in self?.modelChanged() }
        for n in ["AppleInterfaceThemeChangedNotification", "AppleColorPreferencesChangedNotification"] {
            DistributedNotificationCenter.default().addObserver(self, selector: #selector(systemChanged), name: NSNotification.Name(n), object: nil)
        }
        web.load(URLRequest(url: URL(string: "griffouille://app/index.html")!))
    }
    deinit { timer?.invalidate(); DistributedNotificationCenter.default().removeObserver(self) }

    func close() { timer?.invalidate(); timer = nil; model.onChange = nil; web.configuration.userContentController.removeScriptMessageHandler(forName: "griff"); model.save() }

    private var dark: Bool { model.set.theme == 1 || (model.set.theme < 0 && NSApp.effectiveAppearance.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua) }
    private var accent: String { NSColor.controlAccentColor.hex }
    private func chrome() {
        window.appearance = NSAppearance(named: dark ? .darkAqua : .aqua)
        window.backgroundColor = dark ? NSColor(hex: "111115") : NSColor(hex: "F3F0E9")
    }
    @objc private func systemChanged() { DispatchQueue.main.async { [self] in if ready { chrome(); sendState() } } }
    private func modelChanged() { track(model.current); if ready { chrome(); sendState() } }

    // ---- talking to the page
    private func post(_ s: String) {
        guard let d = try? JSONSerialization.data(withJSONObject: [s], options: []), let j = String(data: d, encoding: .utf8) else { return }
        web.evaluateJavaScript("window.__griff(\(j.dropFirst().dropLast()))", completionHandler: nil)
    }
    private func json(_ o: Any) -> String { String(data: (try? JSONSerialization.data(withJSONObject: o)) ?? Data("{}".utf8), encoding: .utf8)! }

    private func sendState() {
        let items = model.all.map { ["style": $0.toWeb(), "builtin": $0.isBuiltin] as [String: Any] }
        var settings = model.set.dict; settings.removeValue(forKey: "hidden"); settings.removeValue(forKey: "selected")
        let labels = ["Repos", "Marche", "Course", "Assis", "Chargement", "Dort", "Réveil", "Patte gauche", "Patte droite", "Deux pattes", "Tire", "Tournis", "Ronron", "Étirement", "Miaule", "Roule", "Écrit", "Triste", "Saute"]
        post("s:" + json(["selected": model.current.id, "items": items, "settings": settings, "acts": labels, "canUndo": !history.isEmpty, "atLogin": model.atLogin,
                          "dark": dark, "accent": accent, "yarn": hasYarn(), "hiddenCount": model.set.hidden.count] as [String: Any]))
    }

    // ---- undo: remembers how the style looked before you started changing it. A quick series of changes (a slider drag) counts as one.
    private func track(_ s: Style) {
        if restoring { return }
        if s.id != histId { history.removeAll(); histId = s.id; histKey = s; return }
        guard let k = histKey, s != k else { return }
        if Date().timeIntervalSince(histAt) > 0.7 { history.append(k); if history.count > 60 { history.removeFirst() }; histAt = Date() }
        histKey = s
    }
    private func undo() {
        guard let old = history.popLast() else { return }
        restoring = true; histAt = .distantPast
        if old.id != model.current.id { let copy = model.current.id; model.select(old.id); model.delete(copy); histId = old.id; histKey = old }   // back to the original
        else { histKey = old; model.restore(old) }
        restoring = false; sendState()
    }

    // ---- what the page asks for
    func userContentController(_ c: WKUserContentController, didReceive m: WKScriptMessage) {
        guard let raw = m.body as? String, let d = (try? JSONSerialization.jsonObject(with: Data(raw.utf8))) as? [String: Any], let t = d["t"] as? String else { return }
        switch t {
        case "ready":
            ready = true; chrome(); track(model.current); sendState(); play(.idle); last = Date()
            timer?.invalidate(); timer = Timer.scheduledTimer(withTimeInterval: 1 / 30.0, repeats: true) { [weak self] _ in self?.tick() }
            RunLoop.main.add(timer!, forMode: .common)
        case "select": if let id = d["id"] as? String { model.select(id) }
        case "edit":
            guard let patch = d["patch"] as? [String: Any] else { break }
            let before = model.current; model.edit { $0.patch(patch) }
            if model.current.id != before.id { history.append(before); histAt = Date(); sendState() }      // the first change to an original made your own copy
        case "undo": undo()
        case "random": model.add(Style.random())
        case "duplicate": model.duplicate()
        case "delete": if let id = d["id"] as? String { model.delete(id); sendState() }
        case "restore": model.restoreBuiltins(); sendState()
        case "setting": if let k = d["key"] as? String, let v = d["value"] { model.setting(k, v); if k == "theme" { chrome() }; sendState() }
        case "play": if let n = (d["act"] as? NSNumber)?.intValue, n >= 0, n < Act.allCases.count { play(Act.allCases[n]); model.sound(act) }
        case "bones": bones = (d["on"] as? Bool) ?? false
        case "turn": if let dx = (d["dx"] as? NSNumber)?.floatValue { anim.heading = wrapAngle(anim.heading + dx * 0.014) }
        case "picture": model.choosePicture()
        case "yarn": toggleYarn(); DispatchQueue.main.asyncAfter(deadline: .now() + 0.45) { [weak self] in self?.sendState() }
        case "login":
            model.loginError = nil; model.atLogin = (d["on"] as? Bool) ?? false
            if let e = model.loginError { let a = NSAlert(); a.messageText = "macOS a refusé"; a.informativeText = e; a.runModal() }
            sendState()
        case "req": answer(d)
        default: break
        }
    }

    private func play(_ a: Act) { act = a; anim.play(a, restart: true); post("a:\(Act.allCases.firstIndex(of: a)!)") }

    /// A picture of a character, on request. Cached, because the page asks for the same ones again and again.
    private func answer(_ m: [String: Any]) {
        guard let args = m["args"] as? [String: Any], let id = (m["id"] as? NSNumber)?.intValue else { return }
        var data: String?
        if (m["op"] as? String) == "thumb", let sd = args["style"] as? [String: Any] {
            var s = Style(); s.patch(sd); let head = (args["kind"] as? String) == "head", key = (head ? "h" : "b") + "\(s)"
            if let c = thumbs[key] { data = c }
            else {
                if thumbs.count > 400 { thumbs.removeAll() }
                if let g = head ? Still.head(s, px: 96) : Still.thumb(s, px: 144), let p = Still.pngData(g) { data = "data:image/png;base64," + p.base64EncodedString(); thumbs[key] = data }
            }
        }
        post("r:" + json(["id": id, "data": data.map { $0 as Any } ?? NSNull()]))
    }

    // ---- the live character, about thirty times a second
    private func tick() {
        guard ready, window.isVisible, !window.isMiniaturized, window.occlusionState.contains(.visible) else { return }
        let now = Date(), dt = Float(min(0.05, max(0.001, now.timeIntervalSince(last)))); last = now
        anim.gait = act == .run ? 2.7 : 1.5; anim.step(dt)
        if act.duration != nil, anim.finished { play(.idle) }
        guard let g = Still.live(anim, model.current, bones: bones && model.current.animal != .picture), let p = Still.pngData(g) else { return }
        post("f:" + p.base64EncodedString())
    }

    func webView(_ w: WKWebView, didFail n: WKNavigation!, withError e: Error) { NSLog("griffouille web: \(e)") }
}
