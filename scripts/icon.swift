// Draws the app icon: swift scripts/icon.swift   (writes Resources/icon.icns and site/icon.png)
import AppKit

func draw(_ px: Int) -> Data {
    let r = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: px, pixelsHigh: px, bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState(); NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: r)
    let t = NSAffineTransform(); t.scale(by: CGFloat(px) / 1024); t.concat()
    func c(_ v: Int) -> NSColor { NSColor(srgbRed: CGFloat(v >> 16) / 255, green: CGFloat(v >> 8 & 255) / 255, blue: CGFloat(v & 255) / 255, alpha: 1) }
    func box(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ q: CGFloat) -> NSBezierPath { NSBezierPath(roundedRect: NSRect(x: x, y: y, width: w, height: h), xRadius: q, yRadius: q) }
    box(100, 100, 824, 824, 186).addClip()
    NSGradient(colors: [c(0xf6ecd8), c(0xe6d6bd)])!.draw(in: NSRect(x: 100, y: 100, width: 824, height: 824), angle: -90)
    // A wooden stamp and the mark it leaves.
    c(0xac412f).setStroke(); let mark = box(262, 196, 500, 110, 55); mark.lineWidth = 26; mark.stroke()
    c(0x6d2a1f).setFill(); box(292, 336, 440, 84, 26).fill()
    NSGradient(colors: [c(0xc9563f), c(0x9c3a29)])!.draw(in: box(330, 408, 364, 92, 40), angle: -90)
    let neck = NSBezierPath(); neck.move(to: NSPoint(x: 430, y: 480)); neck.curve(to: NSPoint(x: 462, y: 640), controlPoint1: NSPoint(x: 478, y: 530), controlPoint2: NSPoint(x: 470, y: 590)); neck.line(to: NSPoint(x: 562, y: 640)); neck.curve(to: NSPoint(x: 594, y: 480), controlPoint1: NSPoint(x: 554, y: 590), controlPoint2: NSPoint(x: 546, y: 530)); neck.close(); c(0xac412f).setFill(); neck.fill()
    NSGradient(colors: [c(0xd8674f), c(0x9c3a29)])!.draw(in: NSBezierPath(ovalIn: NSRect(x: 402, y: 606, width: 220, height: 214)), angle: -90)
    NSGraphicsContext.restoreGraphicsState(); return r.representation(using: .png, properties: [:])!
}
let set = FileManager.default.temporaryDirectory.appendingPathComponent("timbro.iconset"); try? FileManager.default.removeItem(at: set); try! FileManager.default.createDirectory(at: set, withIntermediateDirectories: true)
for s in [16, 32, 128, 256, 512] { try! draw(s).write(to: set.appendingPathComponent("icon_\(s)x\(s).png")); try! draw(s * 2).write(to: set.appendingPathComponent("icon_\(s)x\(s)@2x.png")) }
let p = Process(); p.executableURL = URL(fileURLWithPath: "/usr/bin/iconutil"); p.arguments = ["-c", "icns", set.path, "-o", "Resources/icon.icns"]; try! p.run(); p.waitUntilExit()
try! draw(256).write(to: URL(fileURLWithPath: "site/icon.png"))
