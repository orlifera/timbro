import AppKit
import Observation

/// Knows the current theme and keeps the icons in step with it.
@MainActor @Observable final class Engine {
    static let shared = Engine()
    private(set) var theme: Theme?
    private(set) var fromTavolozza = false
    private(set) var problems: [String: String] = [:]
    private(set) var busy = false
    /// Drawn icons, by path. Thrown away when the theme or the symbol changes.
    private var previews: [String: NSImage] = [:]
    @ObservationIgnored let stamper = Stamper(backups: dataFolder.appendingPathComponent("Icons before Timbro", isDirectory: true), only: customData == nil ? nil : dataFolder)
    /// Tavolozza's palette file, if that app is in use.
    @ObservationIgnored private let paletteFile = customData == nil ? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("Tavolozza/palette.json") : dataFolder.appendingPathComponent("palette.json")
    @ObservationIgnored private var wallpaper: URL?

    func start() {
        readTheme(); every(20) { [weak self] in self?.readTheme() }
        DistributedNotificationCenter.default().addObserver(forName: .init("app.tavolozza.palette"), object: nil, queue: .main) { _ in MainActor.assumeIsolated { Engine.shared.readTheme() } }
    }
    func readTheme() {
        var new: Theme?
        if let d = try? Data(contentsOf: paletteFile), let t = try? JSONDecoder().decode(Theme.self, from: d), t.version == 1 { new = t; fromTavolozza = true; wallpaper = nil }
        else {
            fromTavolozza = false
            guard let u = NSScreen.main.flatMap({ NSWorkspace.shared.desktopImageURL(for: $0) }), u != wallpaper || theme == nil else { return }
            wallpaper = u; new = (try? Extractor.swatches(of: u)).map { Theme(name: u.deletingPathExtension().lastPathComponent, swatches: $0) }
        }
        guard let new = new ?? theme ?? Theme(name: "Timbro", swatches: [Swatch(color: Lab(Ink(0x24405c)), weight: 0.7), Swatch(color: Lab(Ink(0xd08c60)), weight: 0.3)]) as Theme?, new != theme else { return }
        let first = theme == nil; theme = new; previews = [:]
        if !first, store.state.keepUp { stampAll(onlyStamped: true) }
    }
    func preview(_ i: Item) -> NSImage {
        if let p = previews[i.path] { return p }
        guard let theme else { return NSWorkspace.shared.icon(forFile: i.path) }
        let p = Artist.image(stamper.draw(i, theme, px: 384)); Task { previews[i.path] = p }; return p
    }
    func add(_ urls: [URL]) {
        for u in urls {
            let p = u.standardizedFileURL.path; var isFolder: ObjCBool = false
            guard FileManager.default.fileExists(atPath: p, isDirectory: &isFolder), isFolder.boolValue, !store.state.items.contains(where: { $0.path == p }) else { continue }
            store.update { $0.items.append(Item(path: p, symbol: Item.symbol(for: u.lastPathComponent))) }
        }
    }
    func setSymbol(_ s: String?, for path: String) {
        previews[path] = nil; store.update { st in if let k = st.items.firstIndex(where: { $0.path == path }) { st.items[k].symbol = s } }
        if let i = store.state.items.first(where: { $0.path == path }), i.stamped { change([i]) { try $0.stamp($1, $2) } }
    }
    func stamp(_ i: Item) { change([i]) { try $0.stamp($1, $2) } }
    func stampAll(onlyStamped: Bool = false) { change(store.state.items.filter { $0.stamped || !onlyStamped }) { try $0.stamp($1, $2) } }
    func restore(_ i: Item) { change([i]) { s, i, _ in try s.restore(i) } }
    func restoreAll() { change(store.state.items) { s, i, _ in try s.restore(i) } }
    /// Takes an item off the list, with its old icon back on.
    func remove(_ i: Item) { change([i]) { s, i, _ in try s.restore(i) }; if problems[i.path] == nil || !FileManager.default.fileExists(atPath: i.path) { problems[i.path] = nil; store.update { $0.items.removeAll { $0.path == i.path } } } }

    private func change(_ items: [Item], _ work: (Stamper, Item, Theme) throws -> Item) {
        guard let theme else { return }
        busy = true; defer { busy = false }
        for i in items {
            do { let new = try work(stamper, i, theme); problems[i.path] = nil; store.update { s in if let k = s.items.firstIndex(where: { $0.path == i.path }) { s.items[k] = new } } }
            catch { problems[i.path] = error.localizedDescription }
        }
    }
}
