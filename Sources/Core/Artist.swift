import AppKit

extension Ink { var ns: NSColor { let c = channels; return NSColor(srgbRed: c[0], green: c[1], blue: c[2], alpha: 1) } }

/// Draws the icons.
enum Artist {
    static func canvas(_ px: Int, _ draw: (CGContext) -> Void) -> CGImage {
        let c = CGContext(data: nil, width: px, height: px, bitsPerComponent: 8, bytesPerRow: px * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        c.interpolationQuality = .high; NSGraphicsContext.saveGraphicsState(); NSGraphicsContext.current = NSGraphicsContext(cgContext: c, flipped: false)
        draw(c); NSGraphicsContext.restoreGraphicsState(); return c.makeImage()!
    }
    /// The three tones of a folder: its back, and the top and bottom of its front.
    static func tones(_ t: Theme) -> (back: Ink, top: Ink, bottom: Ink, mark: Ink) {
        let a = Lab(t.dark.accent), c = min(0.15, a.chroma * 1.1)
        return (LCH(0.58, c, a.hue).ink, LCH(0.8, c * 0.85, a.hue).ink, LCH(0.7, c, a.hue).ink, LCH(0.4, c * 0.8, a.hue).ink)
    }
    static func folder(_ t: Theme, symbol: String?, px: Int = 1024) -> CGImage {
        canvas(px) { c in
            let k = CGFloat(px) / 1024, tone = tones(t); c.scaleBy(x: k, y: k)
            func round(_ r: CGRect, _ q: CGFloat) -> NSBezierPath { NSBezierPath(roundedRect: r, xRadius: q, yRadius: q) }
            c.saveGState(); c.setShadow(offset: CGSize(width: 0, height: -12 * k), blur: 26 * k, color: CGColor(gray: 0, alpha: 0.28))
            // One layer, so the parts of the back throw a single shadow.
            c.beginTransparencyLayer(auxiliaryInfo: nil); tone.back.ns.setFill()
            round(CGRect(x: 64, y: 170, width: 896, height: 610), 62).fill(); round(CGRect(x: 64, y: 640, width: 390, height: 226), 58).fill()
            let slope = NSBezierPath(); slope.move(to: CGPoint(x: 390, y: 866)); slope.curve(to: CGPoint(x: 560, y: 779), controlPoint1: CGPoint(x: 480, y: 866), controlPoint2: CGPoint(x: 480, y: 779)); slope.line(to: CGPoint(x: 390, y: 700)); slope.close(); slope.fill()
            c.endTransparencyLayer(); c.restoreGState()
            let front = round(CGRect(x: 64, y: 140, width: 896, height: 570), 66)
            NSGradient(starting: tone.top.ns, ending: tone.bottom.ns)!.draw(in: front, angle: -90)
            c.saveGState(); front.addClip(); NSColor.white.withAlphaComponent(0.35).setStroke(); let edge = round(CGRect(x: 62, y: 100, width: 900, height: 608), 66); edge.lineWidth = 6; edge.stroke(); c.restoreGState()
            guard let symbol, let s = NSImage(systemSymbolName: symbol, accessibilityDescription: nil)?.withSymbolConfiguration(.init(pointSize: 260, weight: .semibold).applying(.init(paletteColors: [tone.mark.ns]))) else { return }
            let f = min(1, 330 / max(s.size.width, s.size.height)), w = s.size.width * f, h = s.size.height * f
            s.draw(in: CGRect(x: 512 - w / 2, y: 425 - h / 2, width: w, height: h), from: .zero, operation: .sourceOver, fraction: 0.85)
        }
    }
    /// An app's own icon in the colours of the theme: shadows become the background, lights become the text.
    static func app(_ t: Theme, original: CGImage, px: Int = 1024) -> CGImage {
        let i = canvas(px) { $0.draw(original, in: CGRect(x: 0, y: 0, width: px, height: px)) }
        let s = t.dark, dark = Lab(s.background), mid = Lab(s.accent), light = Lab(s.text)
        func between(_ a: Lab, _ b: Lab, _ k: Double) -> Ink { let l = Lab(l: a.l + (b.l - a.l) * k, a: a.a + (b.a - a.a) * k, b: a.b + (b.b - a.b) * k); return LCH(l.l, l.chroma, l.hue).ink }
        let ramp = (0...255).map { v -> (Double, Double, Double) in
            let x = Double(v) / 255, c = (x < 0.55 ? between(dark, mid, x / 0.55) : between(mid, light, (x - 0.55) / 0.45)).channels; return (c[0], c[1], c[2])
        }
        let c = CGContext(data: nil, width: px, height: px, bitsPerComponent: 8, bytesPerRow: px * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        c.draw(i, in: CGRect(x: 0, y: 0, width: px, height: px))
        let p = c.data!.bindMemory(to: UInt8.self, capacity: px * px * 4)
        for k in stride(from: 0, to: px * px * 4, by: 4) {
            let a = Double(p[k + 3]); if a == 0 { continue }
            let l = (0.299 * Double(p[k]) + 0.587 * Double(p[k + 1]) + 0.114 * Double(p[k + 2])) / a, r = ramp[min(255, max(0, Int(l * 255)))]
            p[k] = UInt8(r.0 * a); p[k + 1] = UInt8(r.1 * a); p[k + 2] = UInt8(r.2 * a)
        }
        return c.makeImage()!
    }
    static func image(_ c: CGImage) -> NSImage { NSImage(cgImage: c, size: NSSize(width: c.width / 2, height: c.height / 2)) }
    /// The largest version of an icon.
    static func pixels(_ i: NSImage, px: Int = 1024) -> CGImage { canvas(px) { _ in i.draw(in: CGRect(x: 0, y: 0, width: px, height: px)) } }
}
