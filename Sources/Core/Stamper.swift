import AppKit

/// Puts icons on folders and apps and takes them off again.
struct Stamper {
    enum Problem: LocalizedError {
        case missing(String), refused(String), outside(String)
        var errorDescription: String? {
            switch self {
            case .missing(let n): "\(n) is not there any more"
            case .refused(let n): "macOS did not allow a new icon for \(n). Check System Settings, Privacy & Security, App Management. Apps from macOS itself can't be changed."
            case .outside(let n): "\(n) is outside the test folder"
            }
        }
    }
    /// Where the icons from before are kept.
    let backups: URL
    /// A development copy may only touch what is in here.
    var only: URL?

    /// macOS keeps a custom icon in a hidden file: inside a folder or app it is called "Icon" and a carriage return.
    static func hasCustomIcon(_ path: String) -> Bool { FileManager.default.fileExists(atPath: path + "/Icon\r") }
    private func check(_ i: Item) throws {
        guard FileManager.default.fileExists(atPath: i.path) else { throw Problem.missing(i.name) }
        let real = URL(fileURLWithPath: i.path).resolvingSymlinksInPath().path
        if let only, !real.hasPrefix(only.resolvingSymlinksInPath().path + "/") { throw Problem.outside(i.name) }
    }
    /// The icon without Timbro's stamp, to draw from.
    func original(_ i: Item) -> NSImage {
        if let b = i.backup, let n = NSImage(contentsOf: backups.appendingPathComponent(b)) { return n }
        if i.stamped, i.isApp, let b = Bundle(path: i.path) {
            let f = (b.infoDictionary?["CFBundleIconFile"] as? String).map { $0.hasSuffix(".icns") ? $0 : $0 + ".icns" }
            if let f, let n = b.resourceURL.flatMap({ NSImage(contentsOf: $0.appendingPathComponent(f)) }) { return n }
        }
        return NSWorkspace.shared.icon(forFile: i.path)
    }
    func draw(_ i: Item, _ t: Theme, px: Int = 1024) -> CGImage { i.isApp ? Artist.app(t, original: Artist.pixels(original(i), px: px), px: px) : Artist.folder(t, symbol: i.symbol, px: px) }

    func stamp(_ item: Item, _ t: Theme) throws -> Item {
        try check(item); var i = item
        let picture = draw(i, t)
        if !i.stamped, Self.hasCustomIcon(i.path) {
            let name = UUID().uuidString + ".png"
            try FileManager.default.createDirectory(at: backups, withIntermediateDirectories: true)
            guard let d = NSBitmapImageRep(cgImage: Artist.pixels(NSWorkspace.shared.icon(forFile: i.path))).representation(using: .png, properties: [:]) else { throw Problem.refused(i.name) }
            try d.write(to: backups.appendingPathComponent(name)); i.backup = name
        }
        guard NSWorkspace.shared.setIcon(Artist.image(picture), forFile: i.path, options: []) else { throw Problem.refused(i.name) }
        i.stamped = true; return i
    }
    func restore(_ item: Item) throws -> Item {
        guard item.stamped else { return item }
        try check(item); var i = item
        let old = i.backup.flatMap { NSImage(contentsOf: backups.appendingPathComponent($0)) }
        guard NSWorkspace.shared.setIcon(old, forFile: i.path, options: []) else { throw Problem.refused(i.name) }
        if let b = i.backup { try? FileManager.default.removeItem(at: backups.appendingPathComponent(b)) }
        i.stamped = false; i.backup = nil; return i
    }
}
