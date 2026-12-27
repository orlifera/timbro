#if DEBUG
import AppKit

/// Draws the window into a file without showing it, for the pictures in the README. Not part of release builds.
@MainActor enum Snapshot {
    static func take(to path: String) {
        let w = MainWindow.make()
        w.appearance = NSAppearance(named: .darkAqua)
        DispatchQueue.main.asyncAfter(deadline: .now() + 1) {
            if let d = ProcessInfo.processInfo.environment["TIMBRO_ICONS"] {
                for i in store.state.items { try? NSBitmapImageRep(cgImage: Engine.shared.stamper.draw(i, Engine.shared.theme!, px: 320)).representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: "\(d)-\(i.name.lowercased()).png")) }
            }
            let v = w.contentView!; v.layoutSubtreeIfNeeded()
            let r = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: Int(v.bounds.width * 2), pixelsHigh: Int(v.bounds.height * 2), bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
            r.size = v.bounds.size; v.cacheDisplay(in: v.bounds, to: r)
            try? r.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: path)); exit(0)
        }
    }
}
#endif
