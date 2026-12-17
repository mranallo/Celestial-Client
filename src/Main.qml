import QtQuick
import QtQuick.Controls
import QtQuick.Dialogs
import QtCore
import QtQuick.Controls.Material

ApplicationWindow {
    id: win
    visible: true
    title: "Celestial Client"
    onClosing: {
        backend.monitor(false)
        prefs.sync()
        Qt.quit()
    }
    width: 520
    height: 624
    minimumWidth: 520
    minimumHeight: 624
    color: "#090c12"
    Material.theme: Material.Dark
    Material.accent: "#539aff"
    Settings {
        id: prefs
        property string updateFeed: "https://github.com/mranallo/Celestial-Client/releases/latest/download"
        property string menuTheme: "Orbit"
        property int modules: 63
        property string effects: "{}"
        property bool addedNowPlaying: false
        property int cape: 0
        property string chatNames: "TechnoLion44"
        Component.onCompleted: {
            if (cape < 0 || cape > 6) cape = 0
            if (!addedNowPlaying) { modules |= 32; addedNowPlaying = true; sync() }
        }
        property string positions: "{}"
        property url musicFolder: ""
        property string playlist: "[]"
        property bool musicLoop: false
        property real musicVolume: 0.5
        // Qt Settings can write defaults for subsequent fields when a key is missing.
        // Append new settings after all fields from previous versions.
        property int activePlaylist: 0
        property string playlistNames: '["My playlist","Playlist 2","Playlist 3"]'
        property string playlist2: "[]"
        property string playlist3: "[]"
        property int crosshairStyle: 0
        function toggleModule(index) {
            modules ^= 1 << index
            if (index === 6) backend.setCustomCrosshair(!!(modules & 64))
        }
    }
    readonly property var themes: backend.menuThemes()
    readonly property var menuColors: themes.find(t => t.name === prefs.menuTheme) || themes[0]
    readonly property var names: ["FPS Display","Keystrokes","Left & right CPS","Peak left CPS","Session timer","Now Playing",
                                  "Crosshair","Local clock","System RAM","Ctrl / Shift","Left CPS graph","FPS graph"]
    Shortcut { sequence: "Ctrl+Q"; onActivated: Qt.quit() }
    Shortcut { sequence: "Ctrl+Return"; onActivated: win.play() }
    property string updateStatus: "Checking for updates…"
    Timer {
        interval: 3600000; running: true; repeat: true; triggeredOnStart: true
        onTriggered: backend.checkUpdates(prefs.updateFeed)
    }
    property string gameVersion: backend.gameVersion()
    onActiveChanged: if (active) gameVersion = backend.gameVersion()
    function play() {
        if (!backend.ready) { Qt.openUrlExternally("https://mcpelauncher.readthedocs.io/en/latest/getting_started/index.html"); return }
        prefs.sync()
        backend.launch(prefs.cape,prefs.chatNames,prefs.effects,!!(prefs.modules & 64))
    }
    component Txt: Text {
        color: "#f1f5ff"; font.pixelSize: 14; font.family: "Inter"
    }
    component Small: Txt {
        color: "#939fb3"; font.pixelSize: 12
    }
    component Panel: Rectangle {
        radius: 14; color: "#12161e"; border.color: "#28354a"
    }
    component Action: Rectangle {
        id: action
        required property string caption
        property bool primary: false
        signal clicked()
        height: 42; width: 160; radius: 9
        color: primary ? (hot.containsMouse ? "#629fff" : "#347ef2") : hot.containsMouse ? "#27364c" : "#1b2534"
        border.color: primary ? "#75adff" : "#354865"
        Behavior on color { ColorAnimation { duration: 110 } }
        Txt { anchors.centerIn: parent; text: action.caption; font.bold: true; font.pixelSize: 13 }
        MouseArea { id: hot; anchors.fill: parent; hoverEnabled: true; cursorShape: Qt.PointingHandCursor; onClicked: action.clicked() }
    }
    Window {
        id: overlay
        objectName: "gameOverlay"
        transientParent: null
        flags: Qt.FramelessWindowHint | Qt.WindowTransparentForInput | Qt.WindowDoesNotAcceptFocus | Qt.WindowStaysOnTopHint
        color: "transparent"
        width: Screen.width
        height: Screen.height
        visible: (backend.gameFocused || backend.active) && !menu.visible
        Component.onCompleted: backend.configure(overlay, false)
        Hud { colors: win.menuColors; visible: backend.active; anchors.fill: parent; settings: prefs; track: menu.track; progress: menu.progress }
        Image {
            objectName: "celestialWatermark"
            source: "qrc:/celestial.svg"
            sourceSize: Qt.size(192,192)
            readonly property bool compact: backend.active || backend.worldPanel
            width: compact ? 36 : 84
            height: width
            x: compact ? parent.width-width-16 : 22
            y: compact ? 16 : 22
            opacity: compact ? 0.86 : 0.96
        }
    }
    GameMenu { id: menu; themes: win.themes; colors: win.menuColors; settings: prefs; names: win.names }
    Connections {
        target: backend
        function onUpdateChecked(result) { win.updateStatus=result }
        function onMenuRequested() {
            if (menu.visible) menu.hide()
            else if (backend.active) menu.openMenu()
        }
        function onGameClosed() { menu.hide() }
    }
    Item {
        width: Math.min(464, win.width - 28); height: 580; anchors.centerIn: parent
        Image { source: "qrc:/celestial.svg"; width: 33; height: 33 }
        Txt { x: 46; y: 5; text: "Celestial Client"; font.pixelSize: 19; font.bold: true }
        Action { x: 196; height: 34; width: 76; caption: "Visuals"; onClicked: visualDialog.visible=true }
        Action { x: 278; height: 34; width: 66; caption: "Chat"; onClicked: chat.open() }
        Action {
            anchors.right: parent.right; height: 34; width: 114
            caption: "Cosmetics"
            onClicked: wardrobe.visible = true
        }
        Panel {
            y: 54; width: parent.width; height: 155; color: "#111b2e"; clip: true
            Canvas {
                anchors.fill: parent
                onPaint: {
                    const c=getContext("2d")
                    let seed=42
                    function rand() { seed=seed*16807%2147483647; return seed/2147483647 }
                    let g=c.createRadialGradient(389,61,8,389,61,200)
                    g.addColorStop(0,"#4382df"); g.addColorStop(0.45,"#1c3868"); g.addColorStop(1,"#111925")
                    c.fillStyle=g; c.fillRect(0,0,width,height)
                    for(let j=0;j<155;j++) {
                        c.fillStyle=rand()>.7?"#c3deff":"#6c93ce"
                        c.fillRect(245+rand()*215,rand()*140,1.6,1.6)
                    }
                    c.fillStyle="#d7eaff"; c.beginPath(); c.arc(389,61,34,0,Math.PI*2); c.fill()
                    for(let k=0;k<3;k++) {
                        c.fillStyle=["#295192","#172e57","#0b1426"][k]
                        for(let i=214;i<470;i+=9) {
                            let h=90+20*k+Math.sin(i/47+k)*21+Math.sin(i/18)*7+rand()*8
                            c.fillRect(i,Math.floor(h/7)*7,9,160)
                        }
                    }
                }
            }
            Rectangle { anchors.fill: parent; color:"transparent"; radius: 14; border.color:"#345480" }
            Small { x: 26; y: 21; color:"#81b4ff"; font.bold:true; text:"PVP   /   LAUNCHER"; font.letterSpacing:1.5 }
            Txt { x: 25; y: 44; font.pixelSize: 28; font.bold:true; text:"Minecraft Bedrock" }
            Action { x: 26; y: 93; width: 145; primary:true; caption: backend.ready ? "▶   Launch game" : "Set up Bedrock"; onClicked: win.play() }
            Action {
                x: 182; y: 93; width: 120; caption: backend.monitoring ? "Stop HUD" : "Attach HUD"
                onClicked: {
                    backend.monitor(!backend.monitoring)
                }
            }
        }
        Panel {
            y: 229; width: parent.width; height: 290
            id: libraryPanel
            property bool packs: false
            Row {
                x: 22; y: 10; spacing: 8
                Action { width: 206; height: 35; caption: "HUD modules"; primary: !libraryPanel.packs; onClicked: libraryPanel.packs=false }
                Action {
                    objectName: "textureTab"
                    width: 206; height: 35; caption: "Texture Packs"; primary: libraryPanel.packs
                    onClicked: { libraryPanel.packs=true; packsView.refresh("") }
                }
            }
            Item {
                id: packsView; objectName: "textureView"
                visible: libraryPanel.packs
                x: 22; y: 55; width: 420; height: 222
                function preview(pack) {
                    previewTitle.text=pack.name
                    tiles.model=backend.packPreview(pack.id)
                    previewDialog.open()
                }
                Popup {
                    id: previewDialog; objectName: "packPreview"; parent: Overlay.overlay
                    anchors.centerIn: parent; modal: true; focus: true
                    width: 456; height: 422; padding: 18
                    background: Panel { border.color: "#395378" }
                    Txt { id: previewTitle; width: 325; elide: Text.ElideRight; font.pixelSize: 18; font.bold: true }
                    Small { y: 27; text: "TEXTURE PREVIEW"; color: "#81b4ff"; font.letterSpacing: 1.2 }
                    Action { x: 340; width: 80; height: 34; caption: "Close"; onClicked: previewDialog.close() }
                    Small { y: 180; anchors.horizontalCenter: parent.horizontalCenter; visible: !tiles.count; text: "No PNG textures available for this pack." }
                    Grid {
                        y: 56; columns: 4; spacing: 8
                        Repeater {
                            id: tiles
                            delegate: Rectangle {
                                required property var modelData
                                width: 99; height: 104; radius: 8; color: "#202939"
                                Image {
                                    x: 17; y: 9; width: 65; height: 65
                                    source: modelData.url; asynchronous: true; smooth: false
                                    sourceSize: Qt.size(256,256); fillMode: Image.PreserveAspectFit
                                }
                                Small { x: 4; y: 81; width: 91; horizontalAlignment: Text.AlignHCenter
                                    text: modelData.label; color: "#c1d1e8"; elide: Text.ElideRight; font.pixelSize: 11 }
                            }
                        }
                    }
                }
                function refresh(message) {
                    packList.model=backend.texturePacks()
                    packHint.text=message || "One pack at a time. Changes apply on next launch."
                }
                Row {
                    spacing: 7
                    Action { width: 162; height: 34; primary: true; caption: "+ Import pack"; onClicked: picker.open() }
                    Action { width: 136; height: 34; caption: "Open folder"; onClicked: backend.openTextureFolder() }
                    Action { width: 108; height: 34; caption: "Refresh"; onClicked: packsView.refresh("") }
                }
                FileDialog {
                    id: picker; title: "Import Bedrock texture pack"
                    nameFilters: ["Bedrock resource packs (*.mcpack *.zip)"]
                    onAccepted: {
                        const error=backend.importTexturePack(selectedFile)
                        packsView.refresh(error || "Imported. Enable the pack below before launching.")
                    }
                }
                ListView {
                    id: packList; y: 43; width: parent.width; height: 146; clip: true; spacing: 4
                    ScrollBar.vertical: ScrollBar {}
                    delegate: Rectangle {
                        required property var modelData
                        width: packList.width-8; height: 71+packDescription.implicitHeight; radius: 8; color: "#1d2532"
                        Image { x: 8; y: 8; width: 38; height: 38; source: modelData.icon; fillMode: Image.PreserveAspectFit }
                        Txt { x: 56; y: 8; width: 154; fontSizeMode: Text.HorizontalFit; minimumPixelSize: 12; textFormat: Text.PlainText; elide: Text.ElideRight; text: modelData.name; font.bold: true }
                        Small { x: 56; y: 30; text: "v"+modelData.version.join(".")+(modelData.enabled?"   •   Active":"") }
                        Rectangle { x: 10; y: 53; width: parent.width-20; height: 1; color: "#303f55" }
                        Small {
                            id: packDescription
                            x: 12; y: 60; width: parent.width-24
                            text: modelData.description; textFormat: Text.PlainText
                            wrapMode: Text.Wrap; color: "#b9c8dd"; lineHeight: 1.15
                        }
                        Action {
                            x: 214; y: 10; width: 88; height: 34; caption: "Preview"
                            onClicked: packsView.preview(modelData)
                        }
                        Action {
                            x: 308; y: 10; width: 96; height: 34
                            primary: !modelData.enabled; caption: modelData.enabled?"Disable":"Enable"
                            onClicked: packsView.refresh(backend.toggleTexturePack(modelData.id,!modelData.enabled))
                        }
                    }
                    Column {
                        anchors.centerIn: parent; spacing: 6; visible: packList.count===0
                        Txt { anchors.horizontalCenter: parent.horizontalCenter; text: "No texture packs yet"; font.bold: true }
                        Small { text: "Import a Bedrock .mcpack or .zip file to get started." }
                    }
                }
                Small { id: packHint; y: 195; width: parent.width; wrapMode: Text.WordWrap; color: "#93bfff" }
            }
            ListView {
                id: moduleList
                visible: !libraryPanel.packs
                x: 22; y: 54; width: 420; height: 228; clip: true
                boundsBehavior: Flickable.StopAtBounds
                ScrollBar.vertical: ScrollBar {
                    id: scroll
                    policy: ScrollBar.AlwaysOn; width: 10; padding: 2
                    background: Item {}
                    contentItem: Rectangle {
                        radius: 3; implicitWidth: 6
                        color: scroll.pressed || scroll.hovered ? "#72b6ff" : "#354967"
                    }
                }
                model: win.names
                delegate: Item {
                    id: moduleRow
                    required property int index
                    required property string modelData
                    property bool checked: !!(prefs.modules & (1<<index))
                    width: moduleList.width-18; height: 38
                    Rectangle { width: parent.width; height: 1; color:"#252a34" }
                    Rectangle {
                        anchors.fill: parent; anchors.margins: 1; radius: 6
                        color: rowHit.containsMouse ? "#1b293f" : "transparent"
                    }
                    Glyph { x: 6; y: 9; name: moduleRow.modelData; ink: moduleRow.checked ? "#7abaff" : "#72819b" }
                    Txt { x: 39; y: 10; text: moduleRow.modelData; color: moduleRow.checked ? "#edf5ff" : "#a3b1c9" }
                    Rectangle {
                        anchors.right: parent.right; y: 9; width: 38; height: 21; radius: 11
                        color: moduleRow.checked ? "#397fef" : "#39414f"
                        Rectangle {
                            x: moduleRow.checked ? 20 : 3; y: 3; width: 15; height: 15; radius: 8; color:"white"
                            Behavior on x { NumberAnimation { duration: 110 } }
                        }
                    }
                    MouseArea { id: rowHit; anchors.fill: parent; hoverEnabled: true; cursorShape:Qt.PointingHandCursor; onClicked: prefs.toggleModule(moduleRow.index) }
                    Loader {
                        active: moduleRow.index === 6; x: parent.width-154; y: 4
                        sourceComponent: CrosshairPicker { colors: win.menuColors; settings: prefs }
                    }
                }
            }
        }
        Small {
            y: 528; width: parent.width; elide:Text.ElideMiddle
            text: backend.status || (!backend.ready ? "Bedrock launcher not detected" :
                win.gameVersion ? "Ready to launch Bedrock " + win.gameVersion : "No compatible Bedrock installation found")
        }
        Small {
            y: 557; width: 360; text: "v"+Qt.application.version+"   •   "+win.updateStatus; color: "#b0c4de"
        }
        Action { x: 368; y: 549; width: 96; height: 34; caption: "Updates"; onClicked: updates.open() }
    }
    Popup {
        id: updates
        anchors.centerIn: parent; width: 460; height: 242; modal: true; focus: true; padding: 20
        background: Panel { border.color: "#36659f" }
        onOpened: { releaseUrl.text=prefs.updateFeed; updateHint.text="Checks at launch and hourly. Signed updates apply when you reopen Celestial. Leave blank to disable checks." }
        Column {
            spacing: 12
            Txt { text: "Automatic updates"; font.bold: true; font.pixelSize: 20 }
            Small { text: "Public GitHub repository or HTTPS release folder" }
            TextField { id: releaseUrl; width: 420; height: 44; selectByMouse: true }
            Small { id: updateHint; width: 420; height: 42; wrapMode: Text.WordWrap }
            Row {
                spacing: 12
                Action { width: 204; caption: "Cancel"; onClicked: updates.close() }
                Action {
                    width: 204; caption: "Save and check"; primary: true
                    onClicked: {
                        let source=releaseUrl.text.trim().replace(/\/+$/, "")
                        if(source && !/^https:\/\/[^\s@?#]+$/i.test(source)){
                            updateHint.text="Enter an HTTPS address without credentials or query parameters."
                            return
                        }
                        const repo=source.match(/^https:\/\/github\.com\/([^/]+\/[^/]+)(?:\/releases(?:\/.*)?)?$/i)
                        prefs.updateFeed=repo?"https://github.com/"+repo[1]+"/releases/latest/download":source
                        prefs.sync()
                        win.updateStatus="Checking for updates…"
                        backend.checkUpdates(prefs.updateFeed)
                        updates.close()
                    }
                }
            }
        }
    }
    Rectangle {
        id: visualDialog; objectName: "visualDialog"
        anchors.fill: parent; color: "#cb060910"; visible: false
        MouseArea { anchors.fill: parent; onClicked: visualDialog.visible=false }
        Effects {
            colors: win.menuColors
            anchors.centerIn: parent; settings: prefs
            onBack: visualDialog.visible=false
        }
        Shortcut { sequence: "Escape"; enabled: visualDialog.visible; onActivated: visualDialog.visible=false }
    }
    Rectangle {
        id: wardrobe
        anchors.fill: parent; color: "#cb060910"; visible: false
        MouseArea { anchors.fill: parent; onClicked: wardrobe.visible = false }
        Cosmetics {
            anchors.centerIn: parent; settings: prefs
            onBack: { prefs.sync(); wardrobe.visible = false }
        }
        Shortcut { sequence: "Escape"; enabled: wardrobe.visible; onActivated: wardrobe.visible = false }
    }
    Popup {
        id: chat
        anchors.centerIn: parent; width: 432; height: 284
        modal: true; focus: true; padding: 22
        background: Panel { border.color: "#36659f" }
        onOpened: { namesInput.text = prefs.chatNames; namesInput.forceActiveFocus() }
        Column {
            spacing: 13
            Txt { text: "Chat badges"; font.pixelSize: 20; font.bold: true }
            Row {
                spacing: 5
                Txt {
                    text: "[CELESTIAL]"; font.bold: true
                    SequentialAnimation on color {
                        running: chat.visible; loops: Animation.Infinite
                        ColorAnimation { from: "#2961ff"; to: "#57d9ff"; duration: 1100; easing.type: Easing.InOutSine }
                        ColorAnimation { to: "#2961ff"; duration: 1100; easing.type: Easing.InOutSine }
                    }
                }
                Txt { text: "<" + (namesInput.text.split(",")[0].trim() || "Player") + "> Hello!"; width: 249; elide: Text.ElideRight }
            }
            Small { text: "Enter gamertags separated by commas." }
            TextField { id: namesInput; width: 388; height: 46; maximumLength: 256; placeholderText: "Gamertag, Friend"; selectByMouse: true }
            Small { text: "Local only. Clear to disable. Applies on launch." }
            Row {
                spacing: 12
                Action { width: 188; caption: "Cancel"; onClicked: chat.close() }
                Action { width: 188; primary: true; caption: "Save"; onClicked: { prefs.chatNames=namesInput.text; prefs.sync(); chat.close() } }
            }
        }
    }
}
