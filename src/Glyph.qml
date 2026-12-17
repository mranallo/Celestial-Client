import QtQuick

Canvas {
    id: glyph
    required property string name
    required property color ink
    width: 20; height: 20
    onInkChanged: requestPaint()
    onNameChanged: requestPaint()
    onPaint: {
        const c=getContext("2d")
        c.clearRect(0,0,width,height)
        c.lineWidth=1.55; c.lineCap="round"; c.lineJoin="round"; c.strokeStyle=ink
        c.beginPath()
        for (const path of backend.glyphs[name] || []) {
            c.moveTo(path[0],path[1])
            for(let i=2;i<path.length;i+=2)c.lineTo(path[i],path[i+1])
        }
        c.stroke()
    }
}
