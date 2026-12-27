import AppKit

/// Set TIMBRO_DATA to run against another folder, for example while developing. Such a copy may only
/// change icons inside that folder.
let customData = ProcessInfo.processInfo.environment["TIMBRO_DATA"]
let dataFolder = customData.map { URL(fileURLWithPath: $0, isDirectory: true) }
    ?? FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("Timbro", isDirectory: true)
let store = Store(folder: dataFolder)

@MainActor func every(_ seconds: TimeInterval, _ work: @escaping @MainActor () -> Void) {
    let t = Timer(timeInterval: seconds, repeats: true) { _ in MainActor.assumeIsolated(work) }
    t.tolerance = seconds / 5; RunLoop.main.add(t, forMode: .common)
}
