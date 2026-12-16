import QtQuick
import QtQuick.Controls
import QtMultimedia
import QtQuick.Dialogs

Rectangle {
    id: panel
    required property var settings
    signal back()
    property var library: ({})
    property var localCovers: ({})
    property var queue: []
    property int current: -1
    readonly property var catalog: backend.trackCatalog()
    readonly property var track: playing && current>=0 && current<queue.length ? info(queue[current]) : null
    function info(id) {
        if(id.startsWith("@local/")){
            const key=id.replace(/\.[^.]+$/,"")
            const name=key.slice(7).replace(/_/g," ")
            const split=name.indexOf(" - ")
            return {title: split>0?name.slice(split+3):name,
                    artist: split>0?name.slice(0,split):"Local music", cover:localCovers[key] || "qrc:/celestial.svg"}
        }
        const key=id.split("/").pop().replace(/\.ogg$/i,"").toLowerCase()
        return catalog[key] || {title: key.replace(/_/g," ").replace(/\b\w/g,c=>c.toUpperCase()),
                                artist: "Unknown artist", cover: "qrc:/celestial.svg"}
    }
    property string problem: ""
    property bool renaming: false
    readonly property bool searching: visible && (search.activeFocus || renameField.activeFocus)
    readonly property int slot: Math.max(0,Math.min(2,settings.activePlaylist))
    readonly property var slots: ["playlist","playlist2","playlist3"]
    readonly property var names: {
        try {
            const saved=JSON.parse(settings.playlistNames)
            if(Array.isArray(saved) && saved.length===3 && saved.every(n=>typeof n==="string" && n.trim()))return saved
        } catch (_) {}
        return ["My playlist","Playlist 2","Playlist 3"]
    }
    readonly property bool playing: player.playbackState === MediaPlayer.PlayingState
    readonly property var results: Object.keys(library).filter(id => {
        const song=info(id)
        const artist=song.artist==="Unknown artist"?"":song.artist
        return (song.title+" "+artist+" "+id).toLowerCase().includes(search.text.trim().toLowerCase())
    }).sort((a,b) => title(a).localeCompare(title(b)))
    width: Math.min(830,parent.width-24); height: Math.min(550,parent.height-24)
    color: "#10141c"; radius: 18; border.color: "#36659f"
    function title(id) { return info(id).title }
    function reloadLibrary() {
        const custom=settings.musicFolder.toString() ? backend.folderTracks(settings.musicFolder) : ({})
        localCovers=backend.importedCovers()
        library=Object.assign({},backend.musicLibrary(),custom,backend.importedTracks())
    }
    onVisibleChanged: {
        if (!visible) { search.focus=false; renaming=false; return }
        reloadLibrary()
        if(current<0)loadQueue()
    }
    function loadQueue() {
        try { queue=JSON.parse(settings[slots[slot]]).filter(id=>typeof id==="string") }
        catch (_) { queue=[] }
        list.positionViewAtBeginning()
    }
    function selectPlaylist(index) {
        if(!Number.isInteger(index) || index<0 || index>=slots.length || index===slot)return
        stop()
        problem=""
        renaming=false
        settings.activePlaylist=index
        settings.sync()
        loadQueue()
        panel.forceActiveFocus()
    }
    function beginRename() {
        renaming=true
        renameField.text=names[slot]
        renameField.forceActiveFocus()
        renameField.selectAll()
    }
    function finishRename(commit) {
        const name=renameField.text.trim()
        if(commit && name){
            const updated=names.slice()
            updated[slot]=name
            settings.playlistNames=JSON.stringify(updated)
            settings.sync()
        }
        renaming=false
        panel.forceActiveFocus()
    }
    function save(items) {
        queue=items
        settings[slots[slot]]=JSON.stringify(items)
        settings.sync()
        panel.forceActiveFocus()
    }
    function importFiles(files) {
        const ids=backend.importMusic(files)
        if(!ids.length){problem="Could not import audio. Choose MP3, OGG, WAV or FLAC files.";return}
        localCovers=backend.importedCovers()
        library=Object.assign({},library,backend.importedTracks())
        const items=queue.slice()
        for(const id of ids)if(!items.includes(id))items.push(id)
        const count=items.length-queue.length
        search.text=""
        save(items)
        list.positionViewAtEnd()
        problem=(count?"Added "+count+" to "+names[slot]+".":"Already in this playlist.")+
                (ids.length<files.length?" Skipped "+(files.length-ids.length)+" files.":"")
    }
    function add(id) {
        problem=""
        save(queue.concat([id]))
        list.positionViewAtEnd()
    }
    function move(i,j) {
        if (j<0 || j>=queue.length) return
        let items = queue.slice()
        items.splice(j,0,items.splice(i,1)[0])
        if (current===i) current=j
        else if(current===j) current=i
        save(items)
    }
    function remove(i) {
        problem=""
        const items = queue.slice()
        items.splice(i,1)
        const resume = current===i && playing
        if(current===i) stop()
        else if(i<current) --current
        save(items)
        if(resume && i<items.length) play(i)
    }
    function stop() { player.stop(); current=-1 }
    function play(i) {
        panel.forceActiveFocus()
        if(i<0 || i>=queue.length) { stop(); return }
        if(!library[queue[i]]){stop();problem="Song unavailable. Check the music folder.";return}
        problem=""
        current=i
        player.stop()
        player.source=library[queue[i]]
        player.play()
    }
    function adjustVolume(direction) {
        settings.musicVolume = Math.max(0,Math.min(100,Math.round(settings.musicVolume*100)+5*direction))/100
    }
    readonly property real progress: current>=0 && player.duration>0 ? Math.min(1,player.position/player.duration) : 0
    function timestamp(ms) {
        const seconds=Math.max(0,Math.floor(ms/1000))
        return Math.floor(seconds/60)+":"+String(seconds%60).padStart(2,"0")
    }
    function skip(direction) {
        if (current<0 || queue.length===0) return
        if (direction<0 && (player.position>=10000 || (current===0 && !settings.musicLoop))) {
            player.position=0
            return
        }
        const target=current+direction
        if (settings.musicLoop) play((target+queue.length)%queue.length)
        else if (target>=0 && target<queue.length) play(target)
    }
    function next() { play(settings.musicLoop && current+1===queue.length ? 0 : current+1) }
    MediaPlayer {
        id: player; objectName: "musicPlayer"
        audioOutput: AudioOutput { volume: panel.settings.musicVolume }
        onMediaStatusChanged: if(mediaStatus===MediaPlayer.EndOfMedia && panel.current>=0) panel.next()
        onErrorOccurred: (error,message)=> { panel.problem=message; panel.stop() }
    }
    Connections {
        target: backend
        function onGameClosed() { panel.stop() }
        function onVolumeRequested(direction) {
            if (!panel.Window.window.visible && panel.current>=0) panel.adjustVolume(direction)
        }
        function onTrackRequested(direction) { if (!panel.Window.window.visible) panel.skip(direction) }
    }
    component Txt: Text {
        textFormat: Text.PlainText; color: "#eaf2ff"; font.pixelSize: 14; verticalAlignment: Text.AlignVCenter; elide: Text.ElideRight
    }
    component Btn: Rectangle {
        id: b
        required property string label
        signal clicked()
        width: 36; height: 34; radius: 7
        opacity: enabled?1:0.4
        color: ma.containsMouse?"#245eb0":"#1a2230"
        border.color: ma.containsMouse?"#5da4ff":"#324662"
        Txt {
            anchors.centerIn: parent; width: parent.width-8
            horizontalAlignment: Text.AlignHCenter; text: b.label; font.bold: true
            fontSizeMode: Text.HorizontalFit; minimumPixelSize: 11
        }
        MouseArea {
            id: ma; anchors.fill: parent; hoverEnabled: true
            cursorShape: Qt.PointingHandCursor; onClicked: b.clicked()
        }
    }
    Btn { x: 18; y: 16; width: 74; label: "‹  Back"; onClicked: panel.back() }
    Txt { x: 108; y: 16; height: 34; text: "♫   Music"; font.pixelSize: 22; font.bold: true }
    Btn {
        objectName: "importMusic"
        x: search.x+search.width-width; y: 16; width: Math.min(126,search.width-184); label: "+  Import music"
        onClicked: {panel.renaming=false; filePicker.open()}
    }
    FileDialog {
        id: filePicker
        title: "Import songs into "+panel.names[panel.slot]
        fileMode: FileDialog.OpenFiles
        nameFilters: ["Audio files (*.ogg *.mp3 *.wav *.flac *.OGG *.MP3 *.WAV *.FLAC)"]
        onAccepted: panel.importFiles(selectedFiles)
    }
    Row {
        x: list.x; y: 16; spacing: 5
        Repeater {
            model: panel.names
            delegate: Btn {
                required property int index
                required property string modelData
                width: (list.width-10)/3
                label: modelData
                Accessible.role: Accessible.PageTab
                Accessible.name: modelData
                Accessible.selected: panel.slot===index
                Accessible.onPressAction: panel.selectPlaylist(index)
                color: panel.slot===index?"#245eb0":"#1a2230"
                border.color: panel.slot===index?"#72b4ff":"#324662"
                onClicked: panel.selectPlaylist(index)
            }
        }
    }
    TextField {
        id: search; objectName: "musicSearch"
        x: 18; y: 66; width: parent.width/2-26; height: 39; leftPadding: 12
        placeholderText: "Search music or artist"; placeholderTextColor: "#92a6c2"
        color: "white"; font.pixelSize: 14; selectByMouse: true
        background: Rectangle { color: "#0b1018"; radius: 8; border.color: search.activeFocus?"#509eff":"#324662" }
        Keys.onEscapePressed: { focus=false; text="" }
        onAccepted: if(panel.results.length)panel.add(panel.results[0])
    }
    Txt {
        visible: !panel.renaming; x: list.x+2; y: 66; height: 39; width: list.width-194
        text: panel.names[panel.slot]+"   ·   "+panel.queue.length; font.bold: true
    }
    TextField {
        id: renameField; objectName: "playlistName"; visible: panel.renaming
        x: list.x; y: 66; width: list.width-194; height: 39; leftPadding: 9
        maximumLength: 32; color: "white"; font.pixelSize: 14; selectByMouse: true
        background: Rectangle { color: "#0b1018"; radius: 8; border.color: "#509eff" }
        onAccepted: panel.finishRename(true)
        Keys.onEscapePressed: panel.finishRename(false)
    }
    Btn {
        objectName: "renamePlaylist"
        anchors.right: parent.right; anchors.rightMargin: 125; y: 68; width: 76
        label: panel.renaming?"Save":"Rename"
        onClicked: panel.renaming?panel.finishRename(true):panel.beginRename()
    }
    Btn {
        objectName: "musicLoopButton"
        anchors.right: parent.right; anchors.rightMargin: 20; y: 68; width: 98
        label: panel.settings.musicLoop ? "↻  Loop on" : "↻  Loop off"
        color: panel.settings.musicLoop ? "#245eb0" : "#1a2230"
        onClicked: {
            panel.settings.musicLoop = !panel.settings.musicLoop
            panel.settings.sync()
            panel.forceActiveFocus()
        }
    }
    ListView {
        id: tracks
        x: 18; y: 116; width: search.width; height: parent.height-242
        model: panel.results; clip: true; spacing: 3
        ScrollBar.vertical: ScrollBar {}
        delegate: Rectangle {
            required property string modelData
            height: 40; width: tracks.width-8; radius: 6
            color: pick.containsMouse?"#204878":"#161e2a"
            Txt { x: 10; width: parent.width-52; height: parent.height; text: panel.title(modelData)+(modelData.startsWith("@local/")?"  ·  "+panel.info(modelData).artist:"") }
            Txt { x: parent.width-32; height: parent.height; text: "+"; color: "#8ebeff"; font.pixelSize: 22 }
            MouseArea {
                id: pick; anchors.fill: parent; hoverEnabled: true; cursorShape: Qt.PointingHandCursor
                onClicked: panel.add(modelData)
            }
        }
        Txt {
            visible: tracks.count===0; anchors.centerIn: parent
            text: Object.keys(panel.library).length?"No matches":"No installed music found"
        }
    }
    ListView {
        id: list; x: parent.width/2+8; y: tracks.y; width: tracks.width; height: tracks.height
        model: panel.queue; clip: true; spacing: 3; reuseItems: false
        ScrollBar.vertical: ScrollBar {}
        delegate: Rectangle {
            required property string modelData
            required property int index
            width: list.width-8; height: 40; radius: 6
            color: index===panel.current?"#21477a":"#161e2a"
            Txt {
                x: 10; height: parent.height; width: parent.width-126
                text: (index+1)+".  "+panel.title(modelData)+(panel.library[modelData]?"":"  (missing)")
                MouseArea { anchors.fill: parent; cursorShape: Qt.PointingHandCursor; onClicked: panel.play(index) }
            }
            Row {
                anchors.right: parent.right; anchors.rightMargin: 4; y: 4; spacing: 3
                Btn { width: 32; height: 32; label: "↑"; enabled: index>0; onClicked: panel.move(index,index-1) }
                Btn { width: 32; height: 32; label: "↓"; enabled: index<list.count-1; onClicked: panel.move(index,index+1) }
                Btn { width: 32; height: 32; label: "×"; onClicked: panel.remove(index) }
            }
        }
        Txt { visible: list.count===0; anchors.centerIn: parent; text: "Select a song to add it"; color: "#91a7c4" }
    }
    Txt {
        x: 20; y: parent.height-119; width: parent.width-(panel.current>=0?156:40); height: 30; color: "#92c1ff"
        text: panel.problem || (panel.current>=0?panel.title(panel.queue[panel.current]):"Turn down Minecraft’s Music slider to avoid overlapping songs.")
    }
    Txt {
        visible: panel.current>=0
        anchors.right: parent.right; anchors.rightMargin: 20; y: parent.height-119; height: 30
        font.pixelSize: 12; color: "#b6cce8"
        text: panel.timestamp(player.position)+" / "+panel.timestamp(player.duration)
    }
    Rectangle {
        x: 20; y: parent.height-81; width: parent.width-40; height: 5; radius: 3
        color: "#29384d"
        Rectangle { width: parent.width*panel.progress; height: parent.height; radius: 3; color: "#60a7ff" }
    }
    Row {
        x: 18; y: parent.height-58; spacing: 6
        Btn { label: "◀"; enabled: panel.current>=0; onClicked: panel.skip(-1) }
        Btn {
            width: 78; label: panel.playing?"Pause":"Play"; enabled: panel.queue.length>0
            onClicked: {
                if(panel.playing)player.pause()
                else if(panel.current<0)panel.play(0)
                else player.play()
            }
        }
        Btn { label: "▶"; enabled: panel.current>=0 && (panel.settings.musicLoop || panel.current+1<panel.queue.length); onClicked: panel.skip(1) }
        Btn { width: 62; label: "Stop"; onClicked: panel.stop() }
        Btn { width: 125; label: "Choose folder"; onClicked: folderPicker.open() }
    }
    FolderDialog {
        id: folderPicker
        title: "Select a folder containing Minecraft OGG music"
        onAccepted: {
            const songs=backend.folderTracks(selectedFolder)
            if(!Object.keys(songs).length){ panel.problem="No OGG tracks in this folder."; return }
            panel.stop()
            panel.problem=""
            panel.settings.musicFolder=selectedFolder
            panel.settings.sync()
            panel.reloadLibrary()
        }
    }
    Txt {
        anchors.right: volumeSlider.left; anchors.rightMargin: 5; anchors.verticalCenter: volumeSlider.verticalCenter
        text: Math.round(panel.settings.musicVolume*100)+"%"; color: "#92c1ff"
    }
    Slider {
        id: volumeSlider
        anchors.right: parent.right; anchors.rightMargin: 16; y: parent.height-61
        width: Math.max(50,Math.min(180,parent.width-450)); height: 40
        value: panel.settings.musicVolume
        onMoved: panel.settings.musicVolume=value
    }
}
