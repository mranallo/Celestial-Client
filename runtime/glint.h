#pragma once
// Four near-black texels at the end of each local glint. Both the pack writer
// and the render callback must agree before a texture is eligible for updates.
#define GLINT_SIDE 128
#define GLINT_BYTES (GLINT_SIDE*GLINT_SIDE*4)
static const unsigned char glintMark[2][16]={
    {9,3,6,255, 3,7,1,255, 5,2,9,255, 2,7,4,255},
    {9,3,6,255, 3,7,1,255, 5,2,9,255, 7,4,2,255}
};
