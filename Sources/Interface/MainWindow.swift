import ServiceManagement
import SwiftUI
import UniformTypeIdentifiers

extension Ink { var color: Color { let c = channels; return Color(.sRGB, red: c[0], green: c[1], blue: c[2]) } }

@MainActor enum MainWindow {
    private static var window: NSWindow?
    static func make() -> NSWindow {
        let w = NSWindow(contentRect: CGRect(x: 0, y: 0, width: 880, height: 600), styleMask: [.titled, .closable, .miniaturizable, .fullSizeContentView], backing: .buffered, defer: false)
        w.title = "Timbro"; w.titleVisibility = .hidden; w.titlebarAppearsTransparent = true; w.isReleasedWhenClosed = false; w.appearance = NSAppearance(named: .darkAqua)
        let v = NSHostingView(rootView: MainView()); v.safeAreaRegions = []; w.contentView = v; w.setContentSize(CGSize(width: 880, height: 600)); w.center(); return w
    }
    static func show() { if window == nil { window = make() }; NSApp.activate(); window?.makeKeyAndOrderFront(nil) }
}

struct MainView: View {
    @State private var chosen: String?
    private var engine: Engine { .shared }
    private var item: Item? { store.state.items.first { $0.path == chosen } ?? store.state.items.first }
    var body: some View {
        if let s = engine.theme?.dark {
            HStack(spacing: 0) {
                Group { if store.state.items.isEmpty { Empty(s: s) } else { shelf(s) } }.frame(width: 580, height: 600)
                Side(s: s, item: item).frame(width: 300, height: 600)
            }
            .background(s.background.color).foregroundStyle(s.text.color).tint(s.accent.color)
            .dropDestination(for: URL.self) { u, _ in engine.add(u); return true }
        }
    }
    private func shelf(_ s: Scheme) -> some View {
        ScrollView {
            LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 8), count: 4), spacing: 14) {
                ForEach(store.state.items) { i in
                    Button { chosen = i.path } label: {
                        VStack(spacing: 6) {
                            Image(nsImage: engine.preview(i)).resizable().scaledToFit().frame(width: 96, height: 96)
                            Text(i.name).font(.system(size: 13)).lineLimit(1)
                            Text(engine.problems[i.path] != nil ? "Problem" : i.stamped ? "Stamped" : "Preview").font(.system(size: 11)).foregroundStyle((engine.problems[i.path] != nil ? s.ansi[1] : i.stamped ? s.accent : s.muted).color)
                        }
                        .frame(maxWidth: .infinity).padding(.vertical, 10).background(i.path == item?.path ? s.surface.color : .clear, in: .rect(cornerRadius: 14)).contentShape(Rectangle())
                    }.buttonStyle(.plain)
                }
            }.padding(EdgeInsets(top: 44, leading: 20, bottom: 24, trailing: 20))
        }.scrollIndicators(.never)
    }
}
@MainActor func chooseThings() {
    let p = NSOpenPanel(); p.canChooseDirectories = true; p.canChooseFiles = true; p.allowsMultipleSelection = true; p.allowedContentTypes = [.folder, .applicationBundle]; p.prompt = "Add"
    if p.runModal() == .OK { Engine.shared.add(p.urls) }
}
private struct Empty: View {
    let s: Scheme
    var body: some View {
        VStack(spacing: 14) {
            if let t = Engine.shared.theme { Image(nsImage: Artist.image(Artist.folder(t, symbol: "seal", px: 512))).resizable().scaledToFit().frame(width: 190) }
            Text("Drop folders and apps here").font(.system(size: 24, weight: .semibold))
            Text("You see the new icon first. Nothing changes until you stamp it.").foregroundStyle(s.subtext.color)
            Button("Choose…", action: chooseThings).controlSize(.large)
        }.frame(maxWidth: .infinity, maxHeight: .infinity)
    }
}
private struct Side: View {
    let s: Scheme, item: Item?
    @State private var login = SMAppService.mainApp.status == .enabled
    private static let symbols = ["arrow.down", "doc.text", "photo", "film", "music.note", "chevron.left.forwardslash.chevron.right", "hammer", "paintbrush", "briefcase", "person", "house", "heart", "star", "book", "graduationcap", "airplane", "water.waves", "bolt", "camera", "gamecontroller", "cart", "archivebox", "lock", "leaf"]
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            if let i = item {
                VStack(alignment: .leading, spacing: 3) {
                    Text(i.name).font(.system(size: 22, weight: .semibold)).lineLimit(1)
                    Text(shownPath(i)).font(.system(size: 12)).foregroundStyle(s.subtext.color).lineLimit(1).truncationMode(.middle)
                }
                if !i.isApp {
                    LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 4), count: 6), spacing: 4) {
                        ForEach(Self.symbols, id: \.self) { n in
                            Button { Engine.shared.setSymbol(i.symbol == n ? nil : n, for: i.path) } label: {
                                Image(systemName: n).font(.system(size: 14)).frame(maxWidth: .infinity).frame(height: 34).foregroundStyle((i.symbol == n ? s.onAccent : s.text).color)
                                    .background(i.symbol == n ? s.accent.color : s.background.color.opacity(0.5), in: .rect(cornerRadius: 8)).contentShape(Rectangle())
                            }.buttonStyle(.plain).accessibilityLabel(n.replacingOccurrences(of: ".", with: " ")).accessibilityAddTraits(i.symbol == n ? .isSelected : [])
                        }
                    }
                } else { Text("The app’s own icon in the colours of the theme. An update of the app brings its old icon back.").font(.system(size: 13)).foregroundStyle(s.subtext.color).fixedSize(horizontal: false, vertical: true) }
                if let p = Engine.shared.problems[i.path] { Text(p).font(.system(size: 12)).foregroundStyle(s.ansi[1].color).fixedSize(horizontal: false, vertical: true) }
                HStack {
                    if i.stamped { Button("Restore") { Engine.shared.restore(i) } } else { Button("Stamp") { Engine.shared.stamp(i) } }
                    Button("Remove") { Engine.shared.remove(i) }.help("Takes it off the list, with its old icon back on")
                }
            }
            Spacer(minLength: 0)
            VStack(alignment: .leading, spacing: 9) {
                Text(Engine.shared.fromTavolozza ? "Colours from Tavolozza" : "Colours from your wallpaper").font(.system(size: 13)).foregroundStyle(s.subtext.color)
                HStack(spacing: 0) { ForEach(Array(([s.accent] + s.ansi[1...6]).enumerated()), id: \.offset) { Rectangle().fill($1.color) } }.frame(height: 14).clipShape(.capsule).accessibilityHidden(true)
                Toggle("Keep up with the colours", isOn: Binding(get: { store.state.keepUp }, set: { v in store.update { $0.keepUp = v } })).help("Stamps again when the wallpaper or Tavolozza’s theme changes")
                Toggle("Open at login", isOn: Binding(get: { login }, set: { on in
                    guard customData == nil else { return }
                    try? on ? SMAppService.mainApp.register() : SMAppService.mainApp.unregister(); login = SMAppService.mainApp.status == .enabled
                }))
            }.toggleStyle(.checkbox)
            if !store.state.items.isEmpty { HStack { Button("Stamp all") { Engine.shared.stampAll() }; Button("Restore all") { Engine.shared.restoreAll() }; Spacer(); Button("Add…", action: chooseThings) } }
        }.padding(EdgeInsets(top: 44, leading: 22, bottom: 22, trailing: 22)).frame(maxHeight: .infinity, alignment: .top).background(s.surface.color)
    }
}
/// The scratch folder of a development copy is of no interest in a picture.
@MainActor private func shownPath(_ i: Item) -> String { customData == nil ? (i.path as NSString).abbreviatingWithTildeInPath : (i.isApp ? "/Applications/" : "~/") + (i.path as NSString).lastPathComponent }
