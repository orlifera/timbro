import Foundation

/// The colours of one appearance. `ansi` holds the sixteen terminal colours: eight normal, eight bright.
struct Scheme: Codable, Equatable {
    var background, surface, border, muted, subtext, text, accent, onAccent: Ink
    var ansi: [Ink]
}

/// What Tavolozza makes of a picture. It is also the file that other apps read: see docs/palette-file.md.
struct Theme: Codable, Equatable {
    var version = 1
    var name: String
    var dark, light: Scheme

    init(name: String, swatches: [Swatch]) { self.name = name; dark = Self.scheme(swatches, dark: true); light = Self.scheme(swatches, dark: false) }

    /// Where the terminal colours sit on the wheel: red, green, yellow, blue, magenta, cyan.
    static let hues: [Double] = [25, 145, 90, 260, 325, 200]
    /// The way from one hue to another, from -180 to 180 degrees.
    static func turn(_ from: Double, _ to: Double) -> Double { let d = (to - from).truncatingRemainder(dividingBy: 360); return d > 180 ? d - 360 : d < -180 ? d + 360 : d }

    private static func scheme(_ s: [Swatch], dark: Bool) -> Scheme {
        let coloured = s.filter { $0.color.chroma > 0.035 }
        // The ground takes the hue of the largest area on its own side of the light.
        let ground = (s.first { dark ? $0.color.l < 0.55 : $0.color.l > 0.6 } ?? s.first)?.color ?? Lab(l: 0.5, a: 0, b: 0)
        let star = coloured.max { score($0) < score($1) }?.color
        let h = ground.chroma > 0.008 ? ground.hue : star?.hue ?? 260, tint = min(ground.chroma, 0.04)
        func grey(_ l: Double, _ c: Double) -> LCH { LCH(l, tint * c, h) }

        let background = grey(dark ? 0.225 : 0.968, dark ? 1 : 0.35).ink
        let surface = grey(dark ? 0.275 : 0.935, dark ? 1 : 0.5).ink
        let accent = (star.map { LCH(dark ? 0.76 : 0.52, min(0.16, max(0.07, $0.chroma)), $0.hue) } ?? grey(dark ? 0.8 : 0.45, 1)).readable(on: background, 4.5)
        // Terminal colours lean towards the picture, but red has to stay red.
        let strength = coloured.isEmpty ? 0.07 : min(0.145, max(0.075, coloured.reduce(0) { $0 + $1.color.chroma * $1.weight } / coloured.reduce(0) { $0 + $1.weight } * 1.15))
        func six(_ lift: Double) -> [Ink] {
            hues.map { base in
                let near = coloured.map { turn(base, $0.color.hue) }.filter { abs($0) < 40 }.min { abs($0) < abs($1) } ?? 0
                return LCH((dark ? 0.75 : 0.51) + lift, strength, base + max(-16, min(16, near * 0.6))).readable(on: background, 4.5)
            }
        }
        let border = grey(dark ? 0.38 : 0.86, 1).ink, muted = grey(dark ? 0.6 : 0.6, 0.9).readable(on: background, 3), subtext = grey(dark ? 0.78 : 0.44, 0.7).readable(on: background, 4.5), text = grey(dark ? 0.94 : 0.25, 0.4).readable(on: background, 7)
        // "Black" and "white" keep their meaning in both appearances.
        let ansi = dark ? [border] + six(0) + [subtext, muted] + six(0.08) + [text] : [text] + six(0) + [subtext, muted] + six(-0.07) + [border]
        let onAccent = [background, text].max { $0.contrast(accent) < $1.contrast(accent) }!
        return Scheme(background: background, surface: surface, border: border, muted: muted, subtext: subtext, text: text, accent: accent, onAccent: onAccent, ansi: ansi)
    }
    /// Strong colours win, and a large area helps a little.
    private static func score(_ s: Swatch) -> Double { s.color.chroma * pow(s.weight, 0.3) * (s.color.l > 0.3 && s.color.l < 0.9 ? 1 : 0.6) }
}
