import AppKit

@MainActor final class AppDelegate: NSObject, NSApplicationDelegate {
    private var item: NSStatusItem?

    func applicationDidFinishLaunching(_ n: Notification) {
        #if DEBUG
        if let p = ProcessInfo.processInfo.environment["TIMBRO_SNAPSHOT"], customData != nil { Engine.shared.start(); Snapshot.take(to: p); return }
        #endif
        if customData == nil, let id = Bundle.main.bundleIdentifier, NSRunningApplication.runningApplications(withBundleIdentifier: id).contains(where: { $0 != .current }) { NSApp.terminate(nil); return }
        NSApp.mainMenu = Self.mainMenu()
        let first = !FileManager.default.fileExists(atPath: dataFolder.path)
        Engine.shared.start()
        let i = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength), m = NSMenu()
        i.button?.image = NSImage(systemSymbolName: "seal", accessibilityDescription: "Timbro")
        for (t, a, k) in [("Open Timbro", #selector(open), ""), ("Stamp Everything Again", #selector(refresh), ""), ("Quit Timbro", #selector(quit), "q")] { m.addItem(withTitle: t, action: a, keyEquivalent: k).target = self }
        i.menu = m; item = i
        if first { MainWindow.show() }
    }
    func applicationShouldHandleReopen(_ s: NSApplication, hasVisibleWindows: Bool) -> Bool { MainWindow.show(); return false }
    @objc private func open() { MainWindow.show() }
    @objc private func refresh() { Engine.shared.stampAll() }
    @objc private func quit() { NSApp.terminate(nil) }

    /// Never on screen, but it is what makes ⌘C and ⌘W work in the window.
    private static func mainMenu() -> NSMenu {
        let main = NSMenu()
        for (title, items) in [("Timbro", [("Quit Timbro", #selector(NSApplication.terminate), "q")]), ("Edit", [("Copy", #selector(NSText.copy(_:)), "c"), ("Select All", #selector(NSText.selectAll), "a")]), ("Window", [("Close", #selector(NSWindow.performClose), "w")])] {
            let m = NSMenu(title: title); for (t, a, k) in items { m.addItem(withTitle: t, action: a, keyEquivalent: k) }
            let i = NSMenuItem(title: title, action: nil, keyEquivalent: ""); i.submenu = m; main.addItem(i)
        }
        return main
    }
}
