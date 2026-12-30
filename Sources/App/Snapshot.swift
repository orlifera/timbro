#if DEBUG
import AppKit

/// Draws the window into a file without showing it, for the pictures in the README. Not part of release builds.
@MainActor enum Snapshot {
    static func take(to path: String) {
        let w = MainWindow.make()
        w.appearance = NSAppearance(named: .darkAqua)
        if let d = ProcessInfo.processInfo.environment["TIMBRO_ICONS"] {
            for i in store.state.items { try? NSBitmapImageRep(cgImage: Engine.shared.stamper.draw(i, Engine.shared.theme!, px: 320)).representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: "\(d)-\(i.name.lowercased()).png")) }
        }
        Shot.save(w, to: path)
    }
}
#endif
