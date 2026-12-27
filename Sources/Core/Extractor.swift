import CoreGraphics
import Foundation
import ImageIO

/// A colour of the picture and how much of the picture it covers, from 0 to 1.
struct Swatch: Equatable { var color: Lab, weight: Double }

enum Extractor {
    enum Problem: LocalizedError { case unreadable(String); var errorDescription: String? { if case .unreadable(let f) = self { "Could not read \(f) as a picture" } else { nil } } }

    static func swatches(of file: URL) throws -> [Swatch] {
        let options: [CFString: Any] = [kCGImageSourceCreateThumbnailFromImageAlways: true, kCGImageSourceThumbnailMaxPixelSize: 112, kCGImageSourceCreateThumbnailWithTransform: true]
        guard let s = CGImageSourceCreateWithURL(file as CFURL, nil), let i = CGImageSourceCreateThumbnailAtIndex(s, 0, options as CFDictionary) else { throw Problem.unreadable(file.lastPathComponent) }
        return swatches(of: pixels(i))
    }
    static func pixels(_ i: CGImage) -> [Ink] {
        let w = i.width, h = i.height; var raw = [UInt8](repeating: 0, count: w * h * 4)
        raw.withUnsafeMutableBytes { p in
            let c = CGContext(data: p.baseAddress, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)
            c?.draw(i, in: CGRect(x: 0, y: 0, width: w, height: h))
        }
        var out: [Ink] = []; out.reserveCapacity(w * h)
        for k in stride(from: 0, to: raw.count, by: 4) where raw[k + 3] >= 200 {
            let r = UInt32(raw[k]), g = UInt32(raw[k + 1]), b = UInt32(raw[k + 2])
            out.append(Ink(r << 16 | g << 8 | b))
        }
        return out
    }
    /// Groups the pixels into at most `count` colours, the largest first. No chance is involved: a picture always gives the same colours.
    static func swatches(of pixels: [Ink], count: Int = 9) -> [Swatch] {
        let points = pixels.map(Lab.init); guard !points.isEmpty else { return [] }
        let n = Double(points.count)
        var mean = Lab(l: 0, a: 0, b: 0); for p in points { mean.l += p.l / n; mean.a += p.a / n; mean.b += p.b / n }
        var centres = [mean]
        // Start from colours that are far apart, so that a small bright spot gets a group too.
        var nearest = points.map { $0.distance(centres[0]) }
        while centres.count < count, let far = nearest.indices.max(by: { nearest[$0] < nearest[$1] }), nearest[far] > 0.0009 {
            centres.append(points[far]); for i in points.indices { nearest[i] = min(nearest[i], points[i].distance(points[far])) }
        }
        var sizes = [Int](repeating: 0, count: centres.count)
        for _ in 0..<14 {
            var sum = [Lab](repeating: Lab(l: 0, a: 0, b: 0), count: centres.count); sizes = sizes.map { _ in 0 }
            for p in points {
                var best = 0, d = Double.infinity
                for (i, c) in centres.enumerated() { let x = p.distance(c); if x < d { d = x; best = i } }
                sum[best].l += p.l; sum[best].a += p.a; sum[best].b += p.b; sizes[best] += 1
            }
            for i in centres.indices where sizes[i] > 0 { let k = Double(sizes[i]); centres[i] = Lab(l: sum[i].l / k, a: sum[i].a / k, b: sum[i].b / k) }
        }
        return centres.indices.filter { sizes[$0] > 0 }.map { Swatch(color: centres[$0], weight: Double(sizes[$0]) / n) }.sorted { $0.weight > $1.weight }
    }
}
