import AppKit
import ServiceManagement

/// Every option of the app. Kept in settings.json, so the Mac and Windows apps share the same names.
struct Settings {
    var selected = "midnight"
    var enabled = true, hidePointer = true, showDot = true, naps = true, sounds = true
    var speech = true, jumps = true, reactErrors = true, reactLoading = true
    var typingMode = 2          // 0 = ignore, 1 = step aside, 2 = the cat types too
    var theme = -1              // -1 follow the Mac, 0 light, 1 dark
    var size = 72.0, opacity = 1.0, dotSize = 100.0, soundVolume = 0.5
    var hidden: [String] = []   // original characters the user deleted

    static let numbers = ["size", "opacity", "dotSize", "soundVolume"], ints = ["typingMode", "theme"]
    static let bools = ["enabled", "hidePointer", "showDot", "naps", "sounds", "speech", "jumps", "reactErrors", "reactLoading"]

    var dict: [String: Any] {
        ["selected": selected, "enabled": enabled, "hidePointer": hidePointer, "showDot": showDot, "naps": naps, "sounds": sounds, "speech": speech, "jumps": jumps,
         "reactErrors": reactErrors, "reactLoading": reactLoading, "typingMode": typingMode, "theme": theme, "size": size, "opacity": opacity, "dotSize": dotSize,
         "soundVolume": soundVolume, "hidden": hidden]
    }
    init() {}
    init(_ d: [String: Any]) {
        if let v = d["selected"] as? String { selected = v }
        if let v = d["hidden"] as? [String] { hidden = v }
        for k in Settings.bools { if let v = d[k] as? Bool { set(k, v) } }
        for k in Settings.numbers + Settings.ints { if let v = (d[k] as? NSNumber)?.doubleValue { set(k, v) } }
    }
    /// Sets one option by name, with the same limits the Windows app uses.
    mutating func set(_ key: String, _ value: Any) {
        let b = value as? Bool, n = (value as? NSNumber)?.doubleValue
        switch key {
        case "enabled": if let b { enabled = b }
        case "hidePointer": if let b { hidePointer = b }
        case "showDot": if let b { showDot = b }
        case "naps": if let b { naps = b }
        case "sounds": if let b { sounds = b }
        case "speech": if let b { speech = b }
        case "jumps": if let b { jumps = b }
        case "reactErrors": if let b { reactErrors = b }
        case "reactLoading": if let b { reactLoading = b }
        case "typingMode": if let n { typingMode = min(2, max(0, Int(n.rounded()))) }
        case "theme": if let n { theme = min(1, max(-1, Int(n.rounded()))) }
        case "size": if let n { size = min(150, max(36, n)) }
        case "opacity": if let n { opacity = min(1, max(0.3, n)) }
        case "dotSize": if let n { dotSize = min(300, max(40, n)) }
        case "soundVolume": if let n { soundVolume = min(1, max(0.05, n)) }
        default: break
        }
    }
}

final class Model {
    var set = Settings()
    private(set) var custom: [Style] = []
    var onToggle: ((Bool) -> Void)?, onStyle: (() -> Void)?, onChange: (() -> Void)?
    private let file = Store.folder.appendingPathComponent("styles.json"), prefs = Store.folder.appendingPathComponent("settings.json")
    private var saving: DispatchWorkItem?
    private(set) var current = Style.builtins[0]

    init() {
        if let x = try? Data(contentsOf: prefs), let d = (try? JSONSerialization.jsonObject(with: x)) as? [String: Any] { set = Settings(d) }
        if let x = try? Data(contentsOf: file) {
            if let l = try? JSONDecoder().decode([Style].self, from: x) { custom = l }
            else { try? FileManager.default.copyItem(at: file, to: Store.folder.appendingPathComponent("styles-unreadable-\(Int(Date().timeIntervalSince1970)).json")) }
        }
        refresh()
    }

    /// What the gallery shows: the originals that were not deleted, then the user's own.
    var all: [Style] { Style.builtins.filter { !set.hidden.contains($0.id) } + custom }
    private func refresh() { current = all.first { $0.id == set.selected } ?? all.first ?? Style.builtins[0]; if current.id != set.selected { set.selected = current.id } }
    private func changed() { refresh(); saveSoon(); onStyle?(); onChange?() }

    func select(_ id: String) { guard all.contains(where: { $0.id == id }) else { return }; set.selected = id; changed() }
    func toggle(_ on: Bool) { guard on != set.enabled else { return }; set.enabled = on; saveSoon(); onToggle?(on); onChange?() }
    func setting(_ key: String, _ value: Any) {
        if key == "enabled", let b = value as? Bool { toggle(b); return }
        set.set(key, value); saveSoon(); onChange?()
    }

    /// Changing an original makes a copy first, so the originals always stay.
    func edit(_ change: (inout Style) -> Void) {
        var s = current; let old = s; change(&s)
        guard s != old else { return }
        if s.isBuiltin { s.id = UUID().uuidString; if s.name == old.name { s.name = "My \(old.name)" }; custom.append(s); set.selected = s.id }
        else if let i = custom.firstIndex(where: { $0.id == s.id }) { custom[i] = s }
        changed()
    }
    func add(_ s: Style) { custom.append(s); set.selected = s.id; changed() }
    func duplicate() { var s = current; s.id = UUID().uuidString; s.name = "My \(s.name.replacingOccurrences(of: "My ", with: ""))"; add(s) }
    func restore(_ s: Style) { if let i = custom.firstIndex(where: { $0.id == s.id }) { custom[i] = s; changed() } }
    /// Deletes a character. Originals are only hidden, and the last one can never go.
    func delete(_ id: String) {
        guard all.count > 1 else { return }
        if Style.builtins.contains(where: { $0.id == id }) { if !set.hidden.contains(id) { set.hidden.append(id) } } else { custom.removeAll { $0.id == id } }
        changed()
    }
    func restoreBuiltins() { set.hidden = []; changed() }

    func usePicture(_ u: URL) {
        let name = UUID().uuidString + "." + u.pathExtension
        do { try FileManager.default.copyItem(at: u, to: Store.folder.appendingPathComponent(name)); edit { $0.animal = .picture; $0.imageFile = name } }
        catch { NSAlert(error: error).runModal() }
    }
    func choosePicture() {
        let p = NSOpenPanel(); p.allowedContentTypes = [.png, .jpeg, .gif, .webP, .heic, .tiff]; p.message = "Choisis une image. Un PNG à fond transparent est idéal."
        if p.runModal() == .OK, let u = p.url { usePicture(u) }
    }

    var atLogin: Bool {
        get { SMAppService.mainApp.status == .enabled }
        set { do { if newValue { try SMAppService.mainApp.register() } else { try SMAppService.mainApp.unregister() } } catch { loginError = error.localizedDescription } }
    }
    var loginError: String?
    func sound(_ a: Act) { if set.sounds { Sounds.shared.play(a, current.animal, volume: set.soundVolume) } }

    func saveSoon() { saving?.cancel(); let w = DispatchWorkItem { [weak self] in self?.save() }; saving = w; DispatchQueue.main.asyncAfter(deadline: .now() + 0.4, execute: w) }
    func save() {
        if let x = try? JSONEncoder().encode(custom) { try? x.write(to: file, options: .atomic) }
        if let x = try? JSONSerialization.data(withJSONObject: set.dict) { try? x.write(to: prefs, options: .atomic) }
    }
}
