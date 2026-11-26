// For virtual Macs without a graphics card: VLC asks for accelerated OpenGL, this gives it what there is.
// Built and loaded by check_playback.py only, never by the application.
#import <Cocoa/Cocoa.h>
#import <OpenGL/OpenGL.h>
#import <objc/runtime.h>

static CGLError ChoosePixelFormat(const CGLPixelFormatAttribute *attributes, CGLPixelFormatObj *format, GLint *count)
{
    CGLError error = CGLChoosePixelFormat(attributes, format, count);
    if (error == kCGLNoError && *format != NULL)
        return error;

    CGLPixelFormatAttribute software[] = { kCGLPFAAllowOfflineRenderers, kCGLPFARendererID,
        (CGLPixelFormatAttribute)kCGLRendererGenericFloatID, (CGLPixelFormatAttribute)0 };
    error = CGLChoosePixelFormat(software, format, count);
    fprintf(stderr, "software_opengl: CGL error %d, %d formats\n", error, *count);
    return error;
}

__attribute__((used)) static struct { const void *replacement; const void *original; } interposers[]
    __attribute__((section("__DATA,__interpose"))) = { { ChoosePixelFormat, CGLChoosePixelFormat } };

static id (*originalInit)(id, SEL, const NSOpenGLPixelFormatAttribute *);

static id InitWithAttributes(id self, SEL command, const NSOpenGLPixelFormatAttribute *attributes)
{
    id format = originalInit(self, command, attributes);
    if (format != nil)
        return format;

    NSOpenGLPixelFormatAttribute software[] = { NSOpenGLPFADoubleBuffer, NSOpenGLPFARendererID,
        kCGLRendererGenericFloatID, 0 };
    format = originalInit([NSOpenGLPixelFormat alloc], command, software);
    fprintf(stderr, "software_opengl: NSOpenGLPixelFormat %s\n", format ? "created" : "failed");
    return format;
}

__attribute__((constructor)) static void Install(void)
{
    Method method = class_getInstanceMethod([NSOpenGLPixelFormat class], @selector(initWithAttributes:));
    originalInit = (void *)method_getImplementation(method);
    method_setImplementation(method, (IMP)InitWithAttributes);
}
