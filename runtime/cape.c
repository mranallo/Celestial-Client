// MCPELauncher game-window extension. Runs on the render thread.
#include <EGL/egl.h>
#include <GLES3/gl31.h>
#include <stdio.h>
#include <time.h>
#include <stdlib.h>
#include <string.h>
#include "glint.h"
#include "fire.h"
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
// Bedrock can retain a previous world's texture while loading a new copy.
static GLuint capes[16];
static int capeCount;
static GLuint nextCape=1;
static long long scanAt;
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
 
enum textureType {CAPES, GLINT, FIRE};
static int markedTexture(GLuint name,enum textureType type) {
    if (!glIsTexture(name)) return 0;
    GLint width=0,height=0;
    glBindTexture(GL_TEXTURE_2D,name);
    GLint bound;
    glGetIntegerv(GL_TEXTURE_BINDING_2D,&bound);
    if ((GLuint)bound!=name) return 0;
    glGetTexLevelParameteriv(GL_TEXTURE_2D,0,GL_TEXTURE_WIDTH,&width);
    if(width!=(type==FIRE?FIRE_WIDTH:type==GLINT?GLINT_SIDE:W)) return 0;
    glGetTexLevelParameteriv(GL_TEXTURE_2D,0,GL_TEXTURE_HEIGHT,&height);
    if(type==FIRE){
        if(height!=FIRE_STRIP_HEIGHT && height!=FIRE_WIDTH)return 0;
    }else if(height!=(type==GLINT?GLINT_SIDE:H))return 0;
    GLuint fb;
    GLint previous;
    glGetIntegerv(GL_READ_FRAMEBUFFER_BINDING,&previous);
    glGenFramebuffers(1,&fb);
    glBindFramebuffer(GL_READ_FRAMEBUFFER,fb);
    glFramebufferTexture2D(GL_READ_FRAMEBUFFER,GL_COLOR_ATTACHMENT0,GL_TEXTURE_2D,name,0);
    unsigned char mark[sizeof signature]={0};
    if(glCheckFramebufferStatus(GL_READ_FRAMEBUFFER)==GL_FRAMEBUFFER_COMPLETE)
        glReadPixels(width-4,height-1,4,1,GL_RGBA,GL_UNSIGNED_BYTE,mark);
    glBindFramebuffer(GL_READ_FRAMEBUFFER,previous);
    glDeleteFramebuffers(1,&fb);
    if(type==CAPES)return !memcmp(mark,signature,sizeof mark);
    if(type==FIRE){
        for(int i=0;i<FIRE_COUNT;i++)
            if(height==(i<4?FIRE_STRIP_HEIGHT:FIRE_WIDTH) && !memcmp(mark,fireMark[i],16))return i+1;
        return 0;
    }
    for(int i=0;i<2;++i)if(!memcmp(mark,glintMark[i],16))return i+1;
    return 0;
}

static int matches(GLuint name){return markedTexture(name,0);}

static unsigned char glintPixels[2*GLINT_BYTES], firePixels[FIRE_BYTES];
struct TextureSet {
    const char *file;
    enum textureType type;
    unsigned char *pixels;
    int choice;
    unsigned next,found;
    const char *resultFile;
};
static struct TextureSet glint={NULL,GLINT,glintPixels,-1,0,0,NULL};
static struct TextureSet fire={NULL,FIRE,firePixels,-1,0,0,NULL};

static int offset(const struct TextureSet *set,int i){
    return set->type==FIRE ? fireOffset(i) : i*GLINT_BYTES;
}

static void pollTextures(struct TextureSet *set){
    if(!set->file)return;
    FILE *f=fopen(set->file,"rb");
    if(!f)return;
    int choice=fgetc(f);
    if(choice>=0 && choice<=(set->type==FIRE?1:5) && choice!=set->choice){
        int count=set->type==FIRE?FIRE_COUNT:2;
        size_t bytes=offset(set,count);
        set->next=0;
        int valid=fread(set->pixels,1,bytes,f)==bytes;
        if(set->type==FIRE){
            for(int i=0;valid && i<FIRE_COUNT;++i)
                valid=!memcmp(set->pixels+fireOffset(i+1)-16,fireMark[i],16);
        }else{
            for(int i=0;valid && i<2;++i)
                valid=!memcmp(set->pixels+(i+1)*GLINT_BYTES-16,glintMark[i],16);
        }
        if(valid){
            // The initial textures already contain the launch selection.
            if(set->choice>=0){set->next=1;set->found=0;}
            set->choice=choice;
        }
    }
    fclose(f);
}

// Only update individually marked textures. Never edit shared terrain atlases.
static void updateTextures(struct TextureSet *set){
    int width=set->type==FIRE?FIRE_WIDTH:GLINT_SIDE;
    unsigned all=(1u<<(set->type==FIRE?FIRE_COUNT:2))-1;
    for(int n=0;n<256 && set->next;n++){
        int i=markedTexture(set->next++,set->type)-1;
        if(i>=0){
            int start=offset(set,i),height=(offset(set,i+1)-start)/(4*width);
            glTexSubImage2D(GL_TEXTURE_2D,0,0,0,width,height,GL_RGBA,GL_UNSIGNED_BYTE,set->pixels+start);
            GLint mip=0;
            glGetTexLevelParameteriv(GL_TEXTURE_2D,1,GL_TEXTURE_WIDTH,&mip);
            if(mip)glGenerateMipmap(GL_TEXTURE_2D);
            set->found|=1u<<i;
        }
        if(set->next>16384 || set->found==all){
            set->next=0;
            FILE *result=set->resultFile?fopen(set->resultFile,"wb"):NULL;
            if(result){
                fputc(set->choice,result);
                fputc(set->found,result);
                fclose(result);
            }
        }
    }
}

// Caller has checked the pixel transfer state. Only Celestial-marked textures qualify.
static void uploadCape(int current,int full) {
    if(full)glTexSubImage2D(GL_TEXTURE_2D,0,0,0,W,H,GL_RGBA,GL_UNSIGNED_BYTE,pixels);
    if(current>=0) {
        glTexSubImage2D(GL_TEXTURE_2D,0,16,16,160,256,GL_RGBA,GL_UNSIGNED_BYTE,animation[current]);
        glTexSubImage2D(GL_TEXTURE_2D,0,192,16,160,256,GL_RGBA,GL_UNSIGNED_BYTE,animation[current]);
    }
    GLint mip=0;
    glGetTexLevelParameteriv(GL_TEXTURE_2D,1,GL_TEXTURE_WIDTH,&mip);
    if(mip)glGenerateMipmap(GL_TEXTURE_2D);
}

static void updateCapes(int current,long long now) {
    int changed=wanted!=applied;
    if(changed || current!=lastFrame || now>=scanAt) {
        int keep=0;
        for(int i=0;i<capeCount;i++){
            if(!matches(capes[i]))continue;
            capes[keep++]=capes[i];
            // A pack reload can replace the image without changing its GL name.
            uploadCape(current,changed || now>=scanAt);
        }
        capeCount=keep;
        if(now>=scanAt || changed){
            nextCape=1;
            scanAt=now+8000;
        }
    }
    // Finish each sweep even if the old atlas is still valid.
    for(int n=0;nextCape && n<192;n++){
        GLuint id=nextCape++;
        if(nextCape>16384)nextCape=0;
        int known=0;
        for(int i=0;i<capeCount;i++)if(capes[i]==id){known=1;break;}
        if(known || !matches(id))continue;
        uploadCape(current,1);
        if(capeCount<(int)(sizeof capes/sizeof capes[0]))capes[capeCount++]=id;
        report("Cape texture loaded");
    }
    if(!capeCount && !nextCape)nextCape=1;
    lastFrame=current;
    applied=wanted;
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
    pollTextures(&glint);
    pollTextures(&fire);
    const int checkCape=nextCape || applied!=wanted || lastFrame!=current || now>=scanAt;
    if(!checkCape && !glint.next && !fire.next)return;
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
    if(glint.next)updateTextures(&glint);
    if(fire.next)updateTextures(&fire);
    if(checkCape)updateCapes(current,now);
    glBindTexture(GL_TEXTURE_2D,old);
}
#ifndef TEST_RENDER
void mod_preinit(void) {}
void mod_init(void) {
    fileName=getenv("CELESTIAL_CAPE_FILE");
    glint.file=getenv("CELESTIAL_GLINT_FILE");
    fire.file=getenv("CELESTIAL_FIRE_FILE");
    fire.resultFile=getenv("CELESTIAL_FIRE_RESULT");
    glint.resultFile=getenv("CELESTIAL_GLINT_RESULT");
    if(!fileName) return;
    game_window_add_swap_buffers_callback(NULL,render);
    report("Cape renderer ready");
}
#endif
