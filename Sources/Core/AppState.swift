import Foundation

/// A folder or an app that Timbro looks after.
struct Item: Codable, Equatable, Identifiable {
    var path: String
    /// The SF Symbol on a folder. nil leaves it plain.
    var symbol: String?
    /// Whether it wears Timbro's icon now.
    var stamped = false
    /// The file with the custom icon it had before, if it had one.
    var backup: String?
    var id: String { path }
    var isApp: Bool { path.hasSuffix(".app") }
    var name: String { ((path as NSString).lastPathComponent as NSString).deletingPathExtension }

    /// A fitting symbol for a folder with a familiar name.
    static func symbol(for name: String) -> String? {
        let n = name.lowercased()
        return [("download", "arrow.down"), ("document", "doc.text"), ("picture", "photo"), ("photo", "photo"), ("movie", "film"), ("video", "film"), ("music", "music.note"), ("desktop", "menubar.dock.rectangle"), ("code", "chevron.left.forwardslash.chevron.right"), ("dev", "chevron.left.forwardslash.chevron.right"), ("project", "hammer"), ("design", "paintbrush"), ("work", "briefcase"), ("dive", "water.waves"), ("travel", "airplane"), ("game", "gamecontroller"), ("book", "book"), ("personal", "person")].first { n.contains($0.0) }?.1
    }
}
struct AppState: Codable, Equatable {
    var items: [Item] = []
    /// Stamp again when the wallpaper or Tavolozza's palette changes.
    var keepUp = false
    init() {}
    init(from d: Decoder) throws {
        let c = try d.container(keyedBy: CodingKeys.self)
        items = try c.decodeIfPresent([Item].self, forKey: .items) ?? []; keepUp = try c.decodeIfPresent(Bool.self, forKey: .keepUp) ?? false
    }
}
