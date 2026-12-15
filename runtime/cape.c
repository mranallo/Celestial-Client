// MCPELauncher game-window extension. Runs on the render thread.
#include <EGL/egl.h>
#include <GLES3/gl31.h>
#include <stdio.h>
#include <time.h>
#include <stdlib.h>
#include <string.h>
#ifndef TEST_RENDER
static PFNGLGETTEXLEVELPARAMETERIVPROC levelInfo;
#define glGetTexLevelParameteriv levelInfo
extern void game_window_add_swap_buffers_callback(void*,void (*)(void*,void*,void*));
extern int __android_log_write(int,const char*,const char*);
#define report(msg) __android_log_write(4,"Celestial",msg)
#else
#define report(msg) puts(msg)
#endif

#define W 1024
#define H 512
static unsigned char pixels[W*H*4];
static const unsigned char signature[] = {255,0,255,255,0,255,255,255,255,255,0,255,0,0,255,255};
static const char *fileName;
static int wanted=-1, applied=-1;
static GLuint cape;
static unsigned frame;
#define FRAMES 157
static int ends[FRAMES], frameCount;
static long long startMs;
static unsigned char animation[FRAMES][160*256*4];
static int lastFrame=-1;
static long long nowMs(void) {
    struct timespec stamp;
    clock_gettime(CLOCK_MONOTONIC,&stamp);
    return (long long)stamp.tv_sec*1000 + stamp.tv_nsec/1000000;
}
 
static int matches(GLuint name) {
    if (!glIsTexture(name)) return 0;
    GLint width=0,height=0;
    glBindTexture(GL_TEXTURE_2D,name);
    GLint bound;
    glGetIntegerv(GL_TEXTURE_BINDING_2D,&bound);
    if ((GLuint)bound!=name) return 0;
    glGetTexLevelParameteriv(GL_TEXTURE_2D,0,GL_TEXTURE_WIDTH,&width);
    if(width!=W) return 0;
    glGetTexLevelParameteriv(GL_TEXTURE_2D,0,GL_TEXTURE_HEIGHT,&height);
    if(height!=H) return 0;
    GLuint fb;
    GLint previous;
    glGetIntegerv(GL_READ_FRAMEBUFFER_BINDING,&previous);
    glGenFramebuffers(1,&fb);
    glBindFramebuffer(GL_READ_FRAMEBUFFER,fb);
    glFramebufferTexture2D(GL_READ_FRAMEBUFFER,GL_COLOR_ATTACHMENT0,GL_TEXTURE_2D,name,0);
    unsigned char mark[sizeof signature]={0};
    if(glCheckFramebufferStatus(GL_READ_FRAMEBUFFER)==GL_FRAMEBUFFER_COMPLETE)
        glReadPixels(W-4,H-1,4,1,GL_RGBA,GL_UNSIGNED_BYTE,mark);
    glBindFramebuffer(GL_READ_FRAMEBUFFER,previous);
    glDeleteFramebuffers(1,&fb);
    return !memcmp(mark,signature,sizeof mark);
}

static void render(void *user,void *display,void *surface) {
    (void)user;(void)display;(void)surface;
    if(!fileName) return;
    ++frame;
    static long long nextCheck;
    long long now=nowMs();
    if(now<nextCheck) return;
    nextCheck=now+30;
#ifndef TEST_RENDER
    if(!levelInfo) levelInfo=(PFNGLGETTEXLEVELPARAMETERIVPROC)eglGetProcAddress("glGetTexLevelParameteriv");
    if(!levelInfo) return;
    if(frame==1) report("Cape graphics active");
#endif
    FILE *f=fopen(fileName,"rb");
    if(!f) return;
    int choice=fgetc(f);
    if(choice<0 || choice>6) { fclose(f); return; }
    if(choice!=wanted) {
        if(fread(pixels,1,sizeof pixels,f)!=sizeof pixels ||
           memcmp(pixels+sizeof pixels-sizeof signature,signature,sizeof signature)) {
            wanted=-1; fclose(f); return;
        }
        frameCount=0;
        if(choice==3 || choice==5) {
            int duration=0;
            for(int i=0;i<FRAMES;i++) {
                int delay=fgetc(f);
                if(delay==EOF && feof(f) && i>0)break;
                if(delay<=0 || fread(animation[i],1,sizeof animation[i],f)!=sizeof animation[i]) {
                    wanted=-1; fclose(f); return;
                }
                ends[frameCount++]=duration+=delay;
            }
            startMs=now;
        }
        lastFrame=-1;
        wanted=choice;
    }
    fclose(f);
    int current=-1;
    if(frameCount) {
        int tick=(now-startMs)%ends[frameCount-1];
        current=0;
        while(tick>=ends[current]) ++current;
        if(ends[current]-tick<30)nextCheck=now+ends[current]-tick;
    }
    static long long verifyAt;
    if(cape && applied==wanted && lastFrame==current && now<verifyAt) return;
    GLint old=0;
    glGetIntegerv(GL_TEXTURE_BINDING_2D,&old);
    const GLenum state[]={GL_PACK_ROW_LENGTH,GL_PACK_SKIP_PIXELS,GL_PACK_SKIP_ROWS,
        GL_UNPACK_ROW_LENGTH,GL_UNPACK_SKIP_PIXELS,GL_UNPACK_SKIP_ROWS,
        GL_PIXEL_PACK_BUFFER_BINDING,GL_PIXEL_UNPACK_BUFFER_BINDING};
    for(int i=0;i<8;i++) {
        GLint value=0;
        glGetIntegerv(state[i],&value);
        if(value) return;
    }
    if(!cape || !matches(cape)) {
        cape=0; applied=-1;
        static GLuint next=1;
        // Budget the search across frames. Only Celestial's marked atlas is writable.
        for(int i=0;i<192;i++) {
            GLuint id=next++;
            if(next>16384) next=1;
            if(matches(id)) { cape=id; break; }
        }
    }
    if(now>=verifyAt) verifyAt=now+1000;
    if(cape && (wanted!=applied || current!=lastFrame)) {
        glBindTexture(GL_TEXTURE_2D,cape);
        if(wanted!=applied) glTexSubImage2D(GL_TEXTURE_2D,0,0,0,W,H,GL_RGBA,GL_UNSIGNED_BYTE,pixels);
        if(current>=0) {
            glTexSubImage2D(GL_TEXTURE_2D,0,16,16,160,256,GL_RGBA,GL_UNSIGNED_BYTE,animation[current]);
            glTexSubImage2D(GL_TEXTURE_2D,0,192,16,160,256,GL_RGBA,GL_UNSIGNED_BYTE,animation[current]);
        }
        lastFrame=current;
        GLint mip=0;
        glGetTexLevelParameteriv(GL_TEXTURE_2D,1,GL_TEXTURE_WIDTH,&mip);
        if(mip) glGenerateMipmap(GL_TEXTURE_2D);
        if(applied!=wanted) report("Cape selection applied");
        applied=wanted;
    }
    glBindTexture(GL_TEXTURE_2D,old);
}
#ifndef TEST_RENDER
void mod_preinit(void) {}
void mod_init(void) {
    fileName=getenv("CELESTIAL_CAPE_FILE");
    if(!fileName) return;
    game_window_add_swap_buffers_callback(NULL,render);
    report("Cape renderer ready");
}
#endif
