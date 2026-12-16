#pragma once

// Normal and soul fire have two animated strips each. Normal fire also has
// two single-frame placeholders. Mark only the bottom edge of the last frame.
#define FIRE_COUNT 6
#define FIRE_WIDTH 16
#define FIRE_STRIP_HEIGHT 512
#define FIRE_STRIP_BYTES (FIRE_WIDTH * FIRE_STRIP_HEIGHT * 4)
#define FIRE_TILE_BYTES (FIRE_WIDTH * FIRE_WIDTH * 4)
#define FIRE_BYTES (4*FIRE_STRIP_BYTES+2*FIRE_TILE_BYTES)
static const unsigned char fireMark[FIRE_COUNT][16]={
    {255,184,55,255, 255,197,62,255, 255,178,49,255, 255,191,53,255},
    {255,184,55,255, 255,197,62,255, 255,178,49,255, 255,191,54,255},
    {64,228,206,255, 62,221,210,255, 69,232,221,255, 64,217,211,255},
    {64,228,206,255, 62,221,210,255, 69,232,221,255, 64,217,212,255},
    {255,184,55,255, 255,197,62,255, 255,178,49,255, 255,191,57,255},
    {255,184,55,255, 255,197,62,255, 255,178,49,255, 255,191,58,255}
};
static inline int fireOffset(int i){
    return i<4 ? i*FIRE_STRIP_BYTES : 4*FIRE_STRIP_BYTES+(i-4)*FIRE_TILE_BYTES;
}
