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
}
