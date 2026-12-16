#define TEST_RENDER
#include "../runtime/cape.c"
#include <assert.h>
#include <unistd.h>

static unsigned char data[GLINT_BYTES];
static void selection(int choice){
    FILE *f=fopen(glint.file,"wb");
    assert(f && fputc(choice,f)!=EOF);
    for(int i=0;i<2;i++){
        memset(data,choice*10+i,sizeof data);
        memcpy(data+sizeof data-16,glintMark[i],16);
        assert(fwrite(data,1,sizeof data,f)==sizeof data);
    }
    fclose(f);
    pollTextures(&glint);
}

int main(void){
    EGLDisplay display=eglGetDisplay(EGL_DEFAULT_DISPLAY);
    if(!eglInitialize(display,NULL,NULL))return 77;
    EGLConfig config; EGLint count;
    const EGLint configAttrs[]={EGL_SURFACE_TYPE,EGL_PBUFFER_BIT,EGL_RENDERABLE_TYPE,EGL_OPENGL_ES3_BIT,EGL_NONE};
    assert(eglChooseConfig(display,configAttrs,&config,1,&count) && count>0);
    const EGLint ctxAttrs[]={EGL_CONTEXT_CLIENT_VERSION,3,EGL_NONE};
    EGLContext ctx=eglCreateContext(display,config,EGL_NO_CONTEXT,ctxAttrs);
    assert(eglMakeCurrent(display,EGL_NO_SURFACE,EGL_NO_SURFACE,ctx));
    GLuint tex[3],fb;
    glGenTextures(3,tex);
    glGenFramebuffers(1,&fb);
    glBindFramebuffer(GL_FRAMEBUFFER,fb);
    for(int i=0;i<3;++i){
        glBindTexture(GL_TEXTURE_2D,tex[i]);
        memset(data,77,sizeof data);
        if(i)memcpy(data+sizeof data-16,glintMark[i-1],16);
        glTexImage2D(GL_TEXTURE_2D,0,GL_RGBA,128,128,0,GL_RGBA,GL_UNSIGNED_BYTE,data);
    }
    char path[]="/tmp/celestial-glint-XXXXXX";
    int fd=mkstemp(path);
    assert(fd>=0);
    close(fd);
    glint.file=path;
    selection(0);
    assert(!glint.next);
    for(int choice=5;choice>=0;--choice){
        selection(choice);
        while(glint.next)updateTextures(&glint);
        assert(glint.found==3);
        for(int i=0;i<3;++i){
            unsigned char sample[4];
            glFramebufferTexture2D(GL_FRAMEBUFFER,GL_COLOR_ATTACHMENT0,GL_TEXTURE_2D,tex[i],0);
            glReadPixels(0,0,1,1,GL_RGBA,GL_UNSIGNED_BYTE,sample);
            assert(sample[0]==(i?choice*10+i-1:77));
        }
        assert(glGetError()==GL_NO_ERROR);
    }
    fire.file=path;
    char status[]="/tmp/celestial-result-XXXXXX";
    fd=mkstemp(status);
    assert(fd>=0);
    close(fd);
    fire.resultFile=status;
    GLuint flames[FIRE_COUNT+1];
    glGenTextures(FIRE_COUNT+1,flames);
    for(int i=0;i<=FIRE_COUNT;i++){
        int h=i<4?512:16;
        memset(data,91,sizeof data);
        if(i<FIRE_COUNT)memcpy(data+16*h*4-16,fireMark[i],16);
        glBindTexture(GL_TEXTURE_2D,flames[i]);
        glTexImage2D(GL_TEXTURE_2D,0,GL_RGBA,16,h,0,GL_RGBA,GL_UNSIGNED_BYTE,data);
    }
    for(int step=0;step<3;step++){
        FILE *f=fopen(path,"wb");
        assert(f && fputc(step%2,f)!=EOF);
        for(int i=0;i<FIRE_COUNT;i++){
            int size=fireOffset(i+1)-fireOffset(i);
            memset(data,step*10+i,size);
            memcpy(data+size-16,fireMark[i],16);
            assert(fwrite(data,1,size,f)==size);
        }
        fclose(f);
        pollTextures(&fire);
        if(!step){assert(!fire.next);continue;}
        while(fire.next)updateTextures(&fire);
        assert(fire.found==63);
        FILE *result=fopen(status,"rb");
        assert(result && fgetc(result)==step%2 && fgetc(result)==63);
        fclose(result);
        for(int i=0;i<=FIRE_COUNT;i++){
            unsigned char sample[4];
            glFramebufferTexture2D(GL_FRAMEBUFFER,GL_COLOR_ATTACHMENT0,GL_TEXTURE_2D,flames[i],0);
            glReadPixels(0,0,1,1,GL_RGBA,GL_UNSIGNED_BYTE,sample);
            assert(sample[0]==(i<FIRE_COUNT?step*10+i:91));
        }
        assert(glGetError()==GL_NO_ERROR);
    }
    unlink(status);
    unlink(path);
    puts("Fire and glint changes, reset and unmarked texture preservation passed");
}
