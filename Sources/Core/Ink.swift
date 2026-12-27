import Foundation

/// One sRGB colour. In JSON it is a string such as "#1b2748".
struct Ink: Codable, Hashable {
    var rgb: UInt32
    init(_ rgb: UInt32) { self.rgb = rgb & 0xffffff }
    init(from d: Decoder) throws {
        let s = try d.singleValueContainer().decode(String.self)
        guard s.count == 7, s.first == "#", let v = UInt32(s.dropFirst(), radix: 16) else { throw DecodingError.dataCorrupted(.init(codingPath: d.codingPath, debugDescription: "Not a colour: \(s)")) }
        self.init(v)
    }
    func encode(to e: Encoder) throws { var c = e.singleValueContainer(); try c.encode(hex) }
    var hex: String { String(format: "#%06x", rgb) }
    var channels: [Double] { [Double(rgb >> 16 & 255) / 255, Double(rgb >> 8 & 255) / 255, Double(rgb & 255) / 255] }
    fileprivate var linear: [Double] { channels.map { $0 <= 0.04045 ? $0 / 12.92 : pow(($0 + 0.055) / 1.055, 2.4) } }
    var luminance: Double { let l = linear; return 0.2126 * l[0] + 0.7152 * l[1] + 0.0722 * l[2] }
    /// The WCAG contrast ratio, from 1 to 21.
    func contrast(_ o: Ink) -> Double { (max(luminance, o.luminance) + 0.05) / (min(luminance, o.luminance) + 0.05) }
}

/// OKLab: equal distances look about equally different, which RGB and HSL do not give.
struct Lab: Equatable {
    var l, a, b: Double
    var chroma: Double { (a * a + b * b).squareRoot() }
    /// Degrees, 0 to 360.
    var hue: Double { let d = atan2(b, a) * 180 / .pi; return d < 0 ? d + 360 : d }
    func distance(_ o: Lab) -> Double { let x = l - o.l, y = a - o.a, z = b - o.b; return x * x + y * y + z * z }
}
extension Lab {
    init(_ ink: Ink) {
        let c = ink.linear
        let x = cbrt(0.4122214708 * c[0] + 0.5363325363 * c[1] + 0.0514459929 * c[2])
        let y = cbrt(0.2119034982 * c[0] + 0.6806995451 * c[1] + 0.1073969566 * c[2])
        let z = cbrt(0.0883024619 * c[0] + 0.2817188376 * c[1] + 0.6299787005 * c[2])
        self.init(l: 0.2104542553 * x + 0.7936177850 * y - 0.0040720468 * z, a: 1.9779984951 * x - 2.4285922050 * y + 0.4505937099 * z, b: 0.0259040371 * x + 0.7827717662 * y - 0.8086757660 * z)
    }
}

/// Lightness, chroma and hue, the form in which the theme is designed.
struct LCH {
    var l, c, h: Double
    init(_ l: Double, _ c: Double, _ h: Double) { self.l = l; self.c = c; self.h = h }
    /// The nearest colour a screen can show: the hue and lightness stay, the chroma gives way.
    var ink: Ink {
        var c = c
        while true {
            let v = linear(c)
            if c <= 0 || v.allSatisfy({ $0 > -0.0005 && $0 < 1.0005 }) {
                let b = v.map { x -> UInt32 in let x = min(1, max(0, x)); return UInt32(((x <= 0.0031308 ? x * 12.92 : 1.055 * pow(x, 1 / 2.4) - 0.055) * 255).rounded()) }
                return Ink(b[0] << 16 | b[1] << 8 | b[2])
            }
            c = max(0, c - 0.004)
        }
    }
    private func linear(_ c: Double) -> [Double] {
        let a = c * cos(h * .pi / 180), b = c * sin(h * .pi / 180)
        let x = pow(l + 0.3963377774 * a + 0.2158037573 * b, 3), y = pow(l - 0.1055613458 * a - 0.0638541728 * b, 3), z = pow(l - 0.0894841775 * a - 1.2914855480 * b, 3)
        return [4.0767416621 * x - 3.3077115913 * y + 0.2309699292 * z, -1.2684380046 * x + 2.6097574011 * y - 0.3413193965 * z, -0.0041960863 * x - 0.7034186147 * y + 1.7076147010 * z]
    }
    /// Moves the lightness away from a background until the text on it can be read.
    func readable(on ground: Ink, _ ratio: Double) -> Ink {
        var t = self; let up = ground.luminance < 0.18
        while t.ink.contrast(ground) < ratio, up ? t.l < 1 : t.l > 0 { t.l = min(1, max(0, t.l + (up ? 0.01 : -0.01))) }
        return t.ink
    }
}
