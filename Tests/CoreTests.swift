import XCTest

final class CoreTests: XCTestCase {
    private let theme = Theme(name: "t", swatches: [Swatch(color: Lab(Ink(0x1b2748)), weight: 0.7), Swatch(color: Lab(Ink(0xcaac7f)), weight: 0.3)])
    private var dir: URL!
    override func setUpWithError() throws { dir = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString); try FileManager.default.createDirectory(at: dir.appendingPathComponent("a folder"), withIntermediateDirectories: true) }
    override func tearDown() { try? FileManager.default.removeItem(at: dir) }
    private var stamper: Stamper { Stamper(backups: dir.appendingPathComponent("backups"), only: dir) }
    private var folder: Item { Item(path: dir.appendingPathComponent("a folder").path, symbol: "photo") }

    func testStampAndRestoreAPlainFolder() throws {
        let i = try stamper.stamp(folder, theme); XCTAssertTrue(i.stamped); XCTAssertNil(i.backup); XCTAssertTrue(Stamper.hasCustomIcon(i.path))
        let again = try stamper.stamp(i, theme); XCTAssertNil(again.backup, "Timbro's own icon is not an original")
        let r = try stamper.restore(again); XCTAssertFalse(r.stamped); XCTAssertFalse(Stamper.hasCustomIcon(i.path))
    }
    func testAnIconFromBeforeComesBack() throws {
        let red = NSImage(size: NSSize(width: 256, height: 256), flipped: false) { NSColor.red.setFill(); $0.fill(); return true }
        XCTAssertTrue(NSWorkspace.shared.setIcon(red, forFile: folder.path, options: []))
        let i = try stamper.stamp(folder, theme); XCTAssertNotNil(i.backup)
        let r = try stamper.restore(i); XCTAssertNil(r.backup); XCTAssertTrue(Stamper.hasCustomIcon(i.path))
        let c = NSBitmapImageRep(cgImage: Artist.pixels(NSWorkspace.shared.icon(forFile: i.path), px: 64)).colorAt(x: 32, y: 32)!.usingColorSpace(.sRGB)!
        XCTAssertGreaterThan(c.redComponent, 0.8); XCTAssertLessThan(c.greenComponent, 0.35)
    }
    func testNothingOutsideTheTestFolder() {
        XCTAssertThrowsError(try stamper.stamp(Item(path: "/Applications"), theme)); XCTAssertThrowsError(try stamper.stamp(Item(path: dir.path + "/gone"), theme))
        XCTAssertThrowsError(try stamper.stamp(Item(path: dir.path + "/../"), theme))
    }
    func testAppIconKeepsItsShape() {
        let round = Artist.canvas(64) { NSColor.white.setFill(); $0.fillEllipse(in: CGRect(x: 8, y: 8, width: 48, height: 48)) }
        let r = NSBitmapImageRep(cgImage: Artist.app(theme, original: round, px: 64))
        XCTAssertEqual(r.colorAt(x: 1, y: 1)!.alphaComponent, 0); XCTAssertEqual(r.colorAt(x: 32, y: 32)!.alphaComponent, 1, accuracy: 0.01)
    }
    func testFamiliarFoldersGetASymbolThatExists() {
        XCTAssertEqual(Item.symbol(for: "Downloads"), "arrow.down"); XCTAssertNil(Item.symbol(for: "xyz"))
        for n in ["Downloads", "Documents", "Pictures", "Movies", "Music", "Desktop", "Code", "Projects", "Design", "Work", "Dives", "Travel", "Games", "Books", "Personal"] { XCTAssertNotNil(Item.symbol(for: n).flatMap { NSImage(systemSymbolName: $0, accessibilityDescription: nil) }, n) }
    }
    func testStore() throws {
        Store(folder: dir).update { $0.items = [self.folder] }; XCTAssertEqual(Store(folder: dir).state.items, [folder])
        try Data("{}".utf8).write(to: dir.appendingPathComponent("state.json")); XCTAssertEqual(Store(folder: dir).state, AppState())
    }
    func testColoursOfAPicture() throws {
        let c = Artist.canvas(100) { NSColor(srgbRed: 0, green: 0, blue: 1, alpha: 1).setFill(); $0.fill(CGRect(x: 0, y: 0, width: 100, height: 100)); NSColor(srgbRed: 1, green: 1, blue: 0, alpha: 1).setFill(); $0.fill(CGRect(x: 0, y: 0, width: 25, height: 100)) }
        let file = dir.appendingPathComponent("two.png"); try XCTUnwrap(NSBitmapImageRep(cgImage: c).representation(using: .png, properties: [:])).write(to: file)
        let s = try Extractor.swatches(of: file); XCTAssertEqual(s, try Extractor.swatches(of: file), "a picture always gives the same colours")
        XCTAssertEqual(s.map(\.weight).reduce(0, +), 1, accuracy: 0.001); XCTAssertEqual(s[0].weight, 0.75, accuracy: 0.03)
        XCTAssertLessThan(s[0].color.distance(Lab(Ink(0x0000ff))), 0.002); XCTAssertLessThan(try XCTUnwrap(s.map { $0.color.distance(Lab(Ink(0xffff00))) }.min()), 0.002)
        XCTAssertEqual(Extractor.swatches(of: [Ink]()), []); XCTAssertEqual(Extractor.swatches(of: [Ink](repeating: Ink(0x336699), count: 50)).count, 1)
        try Data("no".utf8).write(to: file); XCTAssertThrowsError(try Extractor.swatches(of: file)) { XCTAssertTrue($0.localizedDescription.contains("two.png")) }
    }
    func testColoursInJSON() throws {
        XCTAssertEqual(try JSONDecoder().decode([Ink].self, from: Data(##"["#1b2748"]"##.utf8)), [Ink(0x1b2748)]); XCTAssertEqual(String(data: try JSONEncoder().encode([Ink(0x00000f)]), encoding: .utf8), ##"["#00000f"]"##)
        for bad in ["1b2748", "#12", "#gggggg"] { XCTAssertThrowsError(try JSONDecoder().decode([Ink].self, from: Data("[\"\(bad)\"]".utf8)), bad) }
        XCTAssertEqual(Ink(0).contrast(Ink(0xffffff)), 21, accuracy: 0.01)
    }
}
