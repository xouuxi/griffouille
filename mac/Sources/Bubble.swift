import AppKit

/// What the front window's title says about the page: loading, finished, or an error.
enum PageWatch {
    private static let loading = try! NSRegularExpression(pattern: #"^\s*(loading|chargement|connecting|connexion|waiting for|en attente de)\b|\b(loading|chargement)\W*$"#, options: .caseInsensitive)
    private static let error = try! NSRegularExpression(pattern: #"\b(40[0-9]|50[0-9])\b|not found|introuvable|non trouv|can.t be reached|inaccessible|impossible d.acc|err_[a-z_]+|site can.t|connection (timed out|refused|reset)|bad gateway|forbidden|acc[eè]s refus|page cannot be displayed|aucune connexion|no internet|hors connexion"#, options: .caseInsensitive)
    private static let code = try! NSRegularExpression(pattern: #"\b(40[0-9]|50[0-9])\b"#)

    /// Title of the front window. macOS only shows other apps' window titles once "Screen Recording" is allowed for the app; the screen itself is never captured.
    static func title() -> String {
        if let fake = ProcessInfo.processInfo.environment["CATCURSOR_TITLE"] { return fake }
        guard let pid = NSWorkspace.shared.frontmostApplication?.processIdentifier, pid != ProcessInfo.processInfo.processIdentifier,
              let list = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] else { return "" }
        for w in list where (w[kCGWindowOwnerPID as String] as? Int) == Int(pid) && (w[kCGWindowLayer as String] as? Int) == 0 {
            if let n = w[kCGWindowName as String] as? String, !n.isEmpty { return n }
        }
        return ""
    }
    private static func has(_ r: NSRegularExpression, _ t: String) -> Bool { r.firstMatch(in: t, range: NSRange(t.startIndex..., in: t)) != nil }
    private static func has(_ p: String, _ t: String) -> Bool { t.range(of: p, options: [.regularExpression, .caseInsensitive]) != nil }
    static func isLoading(_ t: String) -> Bool { !t.isEmpty && has(loading, t) }
    /// A short line for the cat to say, or nil when the title is not an error page.
    static func errorLine(_ t: String) -> String? {
        guard !t.isEmpty, has(error, t) else { return nil }
        if let m = code.firstMatch(in: t, range: NSRange(t.startIndex..., in: t)), let r = Range(m.range, in: t) {
            switch String(t[r]) {
            case "404": return "Erreur 404... cette page n'existe pas."
            case "403": return "Erreur 403... on n'a pas le droit d'entrer."
            case "401": return "Erreur 401... il faut se connecter."
            case "500", "502", "503", "504": return "Erreur \(t[r])... le serveur est en panne."
            default: break
            }
        }
        if has("timed out|expir|injoignable|reached|accéder|acceder", t) { return "Je n'arrive pas à joindre ce site..." }
        if has("internet|connexion|hors", t) { return "Plus de connexion internet..." }
        return "Oups... une erreur est survenue."
    }
}

/// A speech bubble that floats above the cat. Click-through, so it never gets in the way.
final class Bubble {
    private let win = overlayWindow(CGSize(width: 40, height: 40), level: 2003)
    private let label = NSTextField(labelWithString: "")
    private var text = "", age = 99.0, life = 0.0
    var showing: Bool { age < life }

    init() {
        let v = BubbleView(frame: .zero); v.label = label
        label.font = .systemFont(ofSize: 12, weight: .bold); label.textColor = NSColor(white: 0.1, alpha: 1); label.alignment = .center
        label.maximumNumberOfLines = 3; label.preferredMaxLayoutWidth = 240; label.lineBreakMode = .byWordWrapping
        v.addSubview(label); win.contentView = v
    }
    func say(_ t: String, _ seconds: Double) {
        if t == text, showing { life = age + seconds; return }
        text = t; age = 0; life = seconds; label.stringValue = t
        let fit = label.sizeThatFits(NSSize(width: 240, height: 200))
        let w = ceil(fit.width) + 24, h = ceil(fit.height) + 26
        label.frame = CGRect(x: 12, y: 18, width: ceil(fit.width), height: ceil(fit.height))
        win.setContentSize(CGSize(width: w, height: h)); win.contentView?.needsDisplay = true
    }
    func hush() { if showing { life = min(life, age + 0.35) } }
    func hide() { win.orderOut(nil); age = 99 }

    /// Follows the cat, fades in and out. `head` is the screen point just above the cat's head.
    func step(_ dt: Double, head: CGPoint) {
        age += dt
        guard showing else { if win.isVisible { win.orderOut(nil) }; return }
        let a = min(1, age / 0.15, (life - age) / 0.3)
        win.alphaValue = CGFloat(max(0, a))
        win.setFrameOrigin(CGPoint(x: head.x - win.frame.width / 2, y: head.y))
        if !win.isVisible { win.orderFrontRegardless() }
    }
}

private final class BubbleView: NSView {
    var label: NSTextField?
    override func draw(_ r: NSRect) {
        let tail: CGFloat = 9, body = NSRect(x: 1.5, y: tail + 1.5, width: bounds.width - 3, height: bounds.height - tail - 3)
        let p = NSBezierPath(roundedRect: body, xRadius: 13, yRadius: 13)
        p.move(to: CGPoint(x: bounds.midX - tail, y: body.minY)); p.line(to: CGPoint(x: bounds.midX, y: 1.5)); p.line(to: CGPoint(x: bounds.midX + tail, y: body.minY))
        NSColor(white: 1, alpha: 0.96).setFill(); p.fill()
        NSColor(white: 0, alpha: 0.24).setStroke(); p.lineWidth = 1.2; p.stroke()
    }
}
