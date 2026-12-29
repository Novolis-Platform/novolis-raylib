#include "nvEncodeAPI.h"

#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#ifdef _WIN32
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#define API __declspec(dllexport)
#define LOAD_LIB(name) LoadLibraryA(name)
#define LOAD_SYM(lib, name) GetProcAddress((HMODULE)(lib), name)
#define CLOSE_LIB(lib) FreeLibrary((HMODULE)(lib))
#else
#include <dlfcn.h>
#include <unistd.h>
#define API
#define LOAD_LIB(name) dlopen(name, RTLD_NOW)
#define LOAD_SYM(lib, name) dlsym(lib, name)
#define CLOSE_LIB(lib) dlclose(lib)
#endif

typedef int CUresult;
typedef int CUdevice;
typedef struct CUctx_st* CUcontext;
typedef unsigned long long CUdeviceptr;
typedef struct CUarray_st* CUarray;
typedef struct CUgraphicsResource_st* CUgraphicsResource;
typedef struct CUstream_st* CUstream;

typedef enum {
    CU_MEMORYTYPE_HOST = 0x01,
    CU_MEMORYTYPE_DEVICE = 0x02,
    CU_MEMORYTYPE_ARRAY = 0x03
} CUmemorytype;

typedef struct CUDA_MEMCPY2D_st {
    size_t srcXInBytes;
    size_t srcY;
    CUmemorytype srcMemoryType;
    const void* srcHost;
    CUdeviceptr srcDevice;
    CUarray srcArray;
    size_t srcPitch;
    size_t dstXInBytes;
    size_t dstY;
    CUmemorytype dstMemoryType;
    void* dstHost;
    CUdeviceptr dstDevice;
    CUarray dstArray;
    size_t dstPitch;
    size_t WidthInBytes;
    size_t Height;
} CUDA_MEMCPY2D;

enum { GL_TEXTURE_2D = 0x0DE1, CU_GRAPHICS_REGISTER_FLAGS_READ_ONLY = 0x01, CU_GL_DEVICE_LIST_ALL = 0x01 };

typedef CUresult (*PFN_cuInit)(unsigned int);
typedef CUresult (*PFN_cuDeviceGet)(CUdevice*, int);
typedef CUresult (*PFN_cuGLGetDevices)(unsigned int*, CUdevice*, unsigned int, unsigned int);
typedef CUresult (*PFN_cuCtxGetCurrent)(CUcontext*);
typedef CUresult (*PFN_cuCtxCreate)(CUcontext*, unsigned int, CUdevice);
typedef CUresult (*PFN_cuCtxDestroy)(CUcontext);
typedef CUresult (*PFN_cuCtxSetCurrent)(CUcontext);
typedef CUresult (*PFN_cuCtxSynchronize)(void);
typedef CUresult (*PFN_cuMemAllocPitch)(CUdeviceptr*, size_t*, size_t, size_t, unsigned int);
typedef CUresult (*PFN_cuMemFree)(CUdeviceptr);
typedef CUresult (*PFN_cuGraphicsGLRegisterImage)(CUgraphicsResource*, unsigned int, unsigned int, unsigned int);
typedef CUresult (*PFN_cuGraphicsUnregisterResource)(CUgraphicsResource);
typedef CUresult (*PFN_cuGraphicsMapResources)(unsigned int, CUgraphicsResource*, CUstream);
typedef CUresult (*PFN_cuGraphicsUnmapResources)(unsigned int, CUgraphicsResource*, CUstream);
typedef CUresult (*PFN_cuGraphicsSubResourceGetMappedArray)(CUarray*, CUgraphicsResource, unsigned int, unsigned int);
typedef CUresult (*PFN_cuMemcpy2D)(const CUDA_MEMCPY2D*);
typedef CUresult (*PFN_cuMemcpy2DAsync)(const CUDA_MEMCPY2D*, CUstream);
typedef CUresult (*PFN_cuStreamCreate)(CUstream*, unsigned int);
typedef CUresult (*PFN_cuStreamDestroy)(CUstream);
typedef CUresult (*PFN_cuStreamSynchronize)(CUstream);
typedef NVENCSTATUS (*PFN_NvEncodeAPICreateInstance)(NV_ENCODE_API_FUNCTION_LIST*);
typedef NVENCSTATUS (*PFN_NvEncodeAPIGetMaxSupportedVersion)(uint32_t*);

typedef struct {
    void* cudaLib;
    void* nvencLib;
    PFN_cuInit cuInit;
    PFN_cuDeviceGet cuDeviceGet;
    PFN_cuGLGetDevices cuGLGetDevices;
    PFN_cuCtxGetCurrent cuCtxGetCurrent;
    PFN_cuCtxCreate cuCtxCreate;
    PFN_cuCtxDestroy cuCtxDestroy;
    PFN_cuCtxSetCurrent cuCtxSetCurrent;
    PFN_cuCtxSynchronize cuCtxSynchronize;
    PFN_cuMemAllocPitch cuMemAllocPitch;
    PFN_cuMemFree cuMemFree;
    PFN_cuGraphicsGLRegisterImage cuGraphicsGLRegisterImage;
    PFN_cuGraphicsUnregisterResource cuGraphicsUnregisterResource;
    PFN_cuGraphicsMapResources cuGraphicsMapResources;
    PFN_cuGraphicsUnmapResources cuGraphicsUnmapResources;
    PFN_cuGraphicsSubResourceGetMappedArray cuGraphicsSubResourceGetMappedArray;
    PFN_cuMemcpy2D cuMemcpy2D;
    PFN_cuMemcpy2DAsync cuMemcpy2DAsync;
    PFN_cuStreamCreate cuStreamCreate;
    PFN_cuStreamDestroy cuStreamDestroy;
    PFN_cuStreamSynchronize cuStreamSynchronize;
    PFN_NvEncodeAPICreateInstance NvEncodeAPICreateInstance;
    PFN_NvEncodeAPIGetMaxSupportedVersion NvEncodeAPIGetMaxSupportedVersion;
} Driver;

typedef struct {
    Driver driver;
    CUcontext cuda;
    int ownsCuda;
    void* encoder;
    NV_ENCODE_API_FUNCTION_LIST api;
    CUgraphicsResource graphics[2];
    unsigned int texture[2];
    CUdeviceptr nv12[2];
    CUstream stream;
    size_t pitch;
    NV_ENC_REGISTERED_PTR registered[2];
    NV_ENC_OUTPUT_PTR bitstream;
    NV_ENC_INPUT_PTR mapped;
    int mappedSlot;
    uint8_t* packet;
    int packetCap;
    int width;
    int height;
    int frame;
} Encoder;

static void set_err(char* err, int err_len, const char* text)
{
    if (!err || err_len <= 0)
        return;
    snprintf(err, (size_t)err_len, "%s", text ? text : "nvenc error");
}

static void* load_sym(void* lib, const char* a, const char* b)
{
    void* sym = LOAD_SYM(lib, a);
    if (!sym && b)
        sym = LOAD_SYM(lib, b);
    return sym;
}

static int load_driver(Driver* driver, char* err, int err_len)
{
    memset(driver, 0, sizeof(*driver));
#ifdef _WIN32
    driver->cudaLib = LOAD_LIB("nvcuda.dll");
    driver->nvencLib = LOAD_LIB("nvEncodeAPI64.dll");
#else
    driver->cudaLib = LOAD_LIB("libcuda.so.1");
    driver->nvencLib = LOAD_LIB("libnvidia-encode.so.1");
#endif
    if (!driver->cudaLib || !driver->nvencLib) {
        set_err(err, err_len, "CUDA or NVENC driver library is missing");
        return 1;
    }

    driver->cuInit = (PFN_cuInit)load_sym(driver->cudaLib, "cuInit", NULL);
    driver->cuDeviceGet = (PFN_cuDeviceGet)load_sym(driver->cudaLib, "cuDeviceGet", NULL);
    driver->cuGLGetDevices = (PFN_cuGLGetDevices)load_sym(driver->cudaLib, "cuGLGetDevices_v2", "cuGLGetDevices");
    driver->cuCtxGetCurrent = (PFN_cuCtxGetCurrent)load_sym(driver->cudaLib, "cuCtxGetCurrent", NULL);
    driver->cuCtxCreate = (PFN_cuCtxCreate)load_sym(driver->cudaLib, "cuCtxCreate_v2", "cuCtxCreate");
    driver->cuCtxDestroy = (PFN_cuCtxDestroy)load_sym(driver->cudaLib, "cuCtxDestroy_v2", "cuCtxDestroy");
    driver->cuCtxSetCurrent = (PFN_cuCtxSetCurrent)load_sym(driver->cudaLib, "cuCtxSetCurrent", NULL);
    driver->cuCtxSynchronize = (PFN_cuCtxSynchronize)load_sym(driver->cudaLib, "cuCtxSynchronize", NULL);
    driver->cuMemAllocPitch = (PFN_cuMemAllocPitch)load_sym(driver->cudaLib, "cuMemAllocPitch_v2", "cuMemAllocPitch");
    driver->cuMemFree = (PFN_cuMemFree)load_sym(driver->cudaLib, "cuMemFree_v2", "cuMemFree");
    driver->cuGraphicsGLRegisterImage = (PFN_cuGraphicsGLRegisterImage)load_sym(driver->cudaLib, "cuGraphicsGLRegisterImage", NULL);
    driver->cuGraphicsUnregisterResource = (PFN_cuGraphicsUnregisterResource)load_sym(driver->cudaLib, "cuGraphicsUnregisterResource", NULL);
    driver->cuGraphicsMapResources = (PFN_cuGraphicsMapResources)load_sym(driver->cudaLib, "cuGraphicsMapResources", NULL);
    driver->cuGraphicsUnmapResources = (PFN_cuGraphicsUnmapResources)load_sym(driver->cudaLib, "cuGraphicsUnmapResources", NULL);
    driver->cuGraphicsSubResourceGetMappedArray =
        (PFN_cuGraphicsSubResourceGetMappedArray)load_sym(driver->cudaLib, "cuGraphicsSubResourceGetMappedArray", NULL);
    driver->cuMemcpy2D = (PFN_cuMemcpy2D)load_sym(driver->cudaLib, "cuMemcpy2D_v2", "cuMemcpy2D");
    driver->cuMemcpy2DAsync = (PFN_cuMemcpy2DAsync)load_sym(driver->cudaLib, "cuMemcpy2DAsync_v2", "cuMemcpy2DAsync");
    driver->cuStreamCreate = (PFN_cuStreamCreate)load_sym(driver->cudaLib, "cuStreamCreate", NULL);
    driver->cuStreamDestroy = (PFN_cuStreamDestroy)load_sym(driver->cudaLib, "cuStreamDestroy_v2", "cuStreamDestroy");
    driver->cuStreamSynchronize = (PFN_cuStreamSynchronize)load_sym(driver->cudaLib, "cuStreamSynchronize", NULL);
    driver->NvEncodeAPICreateInstance = (PFN_NvEncodeAPICreateInstance)load_sym(driver->nvencLib, "NvEncodeAPICreateInstance", NULL);
    driver->NvEncodeAPIGetMaxSupportedVersion =
        (PFN_NvEncodeAPIGetMaxSupportedVersion)load_sym(driver->nvencLib, "NvEncodeAPIGetMaxSupportedVersion", NULL);

    if (!driver->cuInit || !driver->cuDeviceGet || !driver->cuCtxCreate || !driver->cuMemAllocPitch || !driver->cuMemcpy2D ||
        !driver->cuGraphicsGLRegisterImage || !driver->NvEncodeAPICreateInstance) {
        set_err(err, err_len, "CUDA or NVENC entry point is missing");
        return 1;
    }

    return 0;
}

static void unload_driver(Driver* driver)
{
    if (driver->nvencLib)
        CLOSE_LIB(driver->nvencLib);
    if (driver->cudaLib)
        CLOSE_LIB(driver->cudaLib);
    memset(driver, 0, sizeof(*driver));
}

static int copy_packed(Encoder* enc, int slot, CUarray array)
{
    CUDA_MEMCPY2D copy;
    memset(&copy, 0, sizeof(copy));
    copy.srcMemoryType = CU_MEMORYTYPE_ARRAY;
    copy.srcArray = array;
    copy.dstMemoryType = CU_MEMORYTYPE_DEVICE;
    copy.dstDevice = enc->nv12[slot];
    copy.dstPitch = enc->pitch;
    copy.WidthInBytes = (size_t)enc->width;
    copy.Height = (size_t)enc->height + (size_t)enc->height / 2u;
    if (enc->stream && enc->driver.cuMemcpy2DAsync)
        return enc->driver.cuMemcpy2DAsync(&copy, enc->stream) == 0 ? 0 : 1;
    return enc->driver.cuMemcpy2D(&copy) == 0 ? 0 : 1;
}

static int ensure_texture(Encoder* enc, int slot, unsigned int texture, char* err, int err_len)
{
    if (enc->graphics[slot] && enc->texture[slot] == texture)
        return 0;
    if (enc->graphics[slot]) {
        enc->driver.cuGraphicsUnregisterResource(enc->graphics[slot]);
        enc->graphics[slot] = NULL;
    }

    if (enc->driver.cuGraphicsGLRegisterImage(&enc->graphics[slot], texture, GL_TEXTURE_2D, CU_GRAPHICS_REGISTER_FLAGS_READ_ONLY) != 0) {
        set_err(err, err_len, "CUDA could not register the NV12 OpenGL texture");
        return 1;
    }

    enc->texture[slot] = texture;
    return 0;
}

static int register_buffer(Encoder* enc, int slot, char* err, int err_len)
{
    NV_ENC_REGISTER_RESOURCE reg;
    memset(&reg, 0, sizeof(reg));
    reg.version = NV_ENC_REGISTER_RESOURCE_VER;
    reg.resourceType = NV_ENC_INPUT_RESOURCE_TYPE_CUDADEVICEPTR;
    reg.width = (uint32_t)enc->width;
    reg.height = (uint32_t)enc->height;
    reg.pitch = (uint32_t)enc->pitch;
    reg.resourceToRegister = (void*)(uintptr_t)enc->nv12[slot];
    reg.bufferFormat = NV_ENC_BUFFER_FORMAT_NV12;
    reg.bufferUsage = NV_ENC_INPUT_IMAGE;
    if (enc->api.nvEncRegisterResource(enc->encoder, &reg) != NV_ENC_SUCCESS) {
        set_err(err, err_len, "NVENC could not register the CUDA NV12 buffer");
        return 1;
    }

    enc->registered[slot] = reg.registeredResource;
    return 0;
}

static int lock_packet(Encoder* enc, int wait, const uint8_t** packet, int* packet_size, char* err, int err_len)
{
    NV_ENC_LOCK_BITSTREAM lock;
    NVENCSTATUS status;
    int attempt;
    memset(&lock, 0, sizeof(lock));
    lock.version = NV_ENC_LOCK_BITSTREAM_VER;
    lock.outputBitstream = enc->bitstream;
    lock.doNotWait = wait ? 0 : 1;
    status = enc->api.nvEncLockBitstream(enc->encoder, &lock);
    for (attempt = 0; !wait && status == NV_ENC_ERR_LOCK_BUSY && attempt < 50; attempt++) {
#ifdef _WIN32
        Sleep(1);
#else
        usleep(1000);
#endif
        status = enc->api.nvEncLockBitstream(enc->encoder, &lock);
    }
    if (status == NV_ENC_ERR_LOCK_BUSY) {
        *packet = NULL;
        *packet_size = 0;
        return 0;
    }
    if (status != NV_ENC_SUCCESS) {
        set_err(err, err_len, "NVENC lock bitstream failed");
        return 1;
    }

    int size = (int)lock.bitstreamSizeInBytes;
    if (size > enc->packetCap) {
        uint8_t* grown = (uint8_t*)realloc(enc->packet, (size_t)size);
        if (!grown) {
            enc->api.nvEncUnlockBitstream(enc->encoder, enc->bitstream);
            set_err(err, err_len, "NVENC packet buffer allocation failed");
            return 1;
        }
        enc->packet = grown;
        enc->packetCap = size;
    }

    memcpy(enc->packet, lock.bitstreamBufferPtr, (size_t)size);
    enc->api.nvEncUnlockBitstream(enc->encoder, enc->bitstream);
    *packet = enc->packet;
    *packet_size = size;
    return 0;
}

static int submit(Encoder* enc, int eos, const uint8_t** packet, int* packet_size, char* err, int err_len)
{
    *packet = NULL;
    *packet_size = 0;

    NV_ENC_PIC_PARAMS pic;
    memset(&pic, 0, sizeof(pic));
    pic.version = NV_ENC_PIC_PARAMS_VER;
    pic.inputWidth = (uint32_t)enc->width;
    pic.inputHeight = (uint32_t)enc->height;
    pic.inputPitch = (uint32_t)enc->pitch;
    pic.inputBuffer = eos ? NULL : enc->mapped;
    pic.outputBitstream = enc->bitstream;
    pic.bufferFmt = NV_ENC_BUFFER_FORMAT_NV12;
    pic.pictureStruct = NV_ENC_PIC_STRUCT_FRAME;
    pic.frameIdx = (uint32_t)enc->frame;
    pic.encodePicFlags = eos ? NV_ENC_PIC_FLAG_EOS : 0;

    NVENCSTATUS status = enc->api.nvEncEncodePicture(enc->encoder, &pic);
    if (status == NV_ENC_ERR_NEED_MORE_INPUT)
        return 0;
    if (status != NV_ENC_SUCCESS) {
        set_err(err, err_len, "NVENC encode picture failed");
        return 1;
    }

    return lock_packet(enc, eos ? 0 : 1, packet, packet_size, err, err_len);
}

API int novolis_scene_nvenc_copy(void* encoder, unsigned int gl_texture, int slot, char* err, int err_len);
API void novolis_scene_nvenc_close(void* encoder);

API int novolis_scene_nvenc_available(void)
{
    Driver driver;
    char err[8];
    if (load_driver(&driver, err, (int)sizeof(err)) != 0) {
        unload_driver(&driver);
        return 0;
    }

    int ok = driver.cuInit(0) == 0;
    unload_driver(&driver);
    return ok;
}

API int novolis_scene_nvenc_open(int width, int height, int fps, void** encoder, char* err, int err_len)
{
    if (!encoder || width < 2 || height < 2 || (width & 1) || (height & 1) || fps <= 0) {
        set_err(err, err_len, "NVENC needs even dimensions and a positive frame rate");
        return 1;
    }

    Encoder* enc = (Encoder*)calloc(1, sizeof(Encoder));
    if (!enc) {
        set_err(err, err_len, "NVENC encoder allocation failed");
        return 1;
    }

    enc->width = width;
    enc->height = height;
    if (load_driver(&enc->driver, err, err_len) != 0)
        goto fail;
    if (enc->driver.cuInit(0) != 0) {
        set_err(err, err_len, "CUDA init failed");
        goto fail;
    }

    if (enc->driver.NvEncodeAPIGetMaxSupportedVersion) {
        uint32_t driverVersion = 0;
        if (enc->driver.NvEncodeAPIGetMaxSupportedVersion(&driverVersion) == NV_ENC_SUCCESS) {
            uint32_t driverMajor = driverVersion & 0xffu;
            uint32_t driverMinor = driverVersion >> 24;
            if (driverMajor < NVENCAPI_MAJOR_VERSION ||
                (driverMajor == NVENCAPI_MAJOR_VERSION && driverMinor < NVENCAPI_MINOR_VERSION)) {
                set_err(err, err_len, "NVIDIA driver NVENC API is older than this helper");
                goto fail;
            }
        }
    }

    CUdevice device = 0;
    unsigned int count = 0;
    if (!enc->driver.cuGLGetDevices || enc->driver.cuGLGetDevices(&count, &device, 1, CU_GL_DEVICE_LIST_ALL) != 0 || count == 0) {
        if (enc->driver.cuDeviceGet(&device, 0) != 0) {
            set_err(err, err_len, "No CUDA device is available");
            goto fail;
        }
    }

    CUcontext current = NULL;
    if (enc->driver.cuCtxGetCurrent)
        enc->driver.cuCtxGetCurrent(&current);
    if (current) {
        enc->cuda = current;
    } else if (enc->driver.cuCtxCreate(&enc->cuda, 0, device) != 0) {
        set_err(err, err_len, "CUDA context create failed");
        goto fail;
    } else {
        enc->ownsCuda = 1;
    }

    if (enc->driver.cuCtxSetCurrent)
        enc->driver.cuCtxSetCurrent(enc->cuda);

    memset(&enc->api, 0, sizeof(enc->api));
    enc->api.version = NV_ENCODE_API_FUNCTION_LIST_VER;
    if (enc->driver.NvEncodeAPICreateInstance(&enc->api) != NV_ENC_SUCCESS) {
        set_err(err, err_len, "NvEncodeAPICreateInstance failed");
        goto fail;
    }

    NV_ENC_OPEN_ENCODE_SESSION_EX_PARAMS session;
    memset(&session, 0, sizeof(session));
    session.version = NV_ENC_OPEN_ENCODE_SESSION_EX_PARAMS_VER;
    session.deviceType = NV_ENC_DEVICE_TYPE_CUDA;
    session.device = enc->cuda;
    session.apiVersion = NVENCAPI_VERSION;
    if (enc->api.nvEncOpenEncodeSessionEx(&session, &enc->encoder) != NV_ENC_SUCCESS) {
        set_err(err, err_len, "NVENC session open failed");
        goto fail;
    }

    NV_ENC_PRESET_CONFIG preset;
    memset(&preset, 0, sizeof(preset));
    preset.version = NV_ENC_PRESET_CONFIG_VER;
    preset.presetCfg.version = NV_ENC_CONFIG_VER;
    NVENCSTATUS presetStatus = NV_ENC_ERR_GENERIC;
    if (enc->api.nvEncGetEncodePresetConfigEx)
        presetStatus = enc->api.nvEncGetEncodePresetConfigEx(
            enc->encoder, NV_ENC_CODEC_H264_GUID, NV_ENC_PRESET_P2_GUID, NV_ENC_TUNING_INFO_LOW_LATENCY, &preset);
    if (presetStatus != NV_ENC_SUCCESS)
        presetStatus = enc->api.nvEncGetEncodePresetConfig(enc->encoder, NV_ENC_CODEC_H264_GUID, NV_ENC_PRESET_P2_GUID, &preset);
    if (presetStatus != NV_ENC_SUCCESS) {
        set_err(err, err_len, "NVENC preset config failed");
        goto fail;
    }

    preset.presetCfg.gopLength = (uint32_t)fps * 2u;
    preset.presetCfg.frameIntervalP = 1;
    preset.presetCfg.rcParams.rateControlMode = NV_ENC_PARAMS_RC_VBR;
    preset.presetCfg.rcParams.targetQuality = 16;
    preset.presetCfg.rcParams.enableLookahead = 0;
    preset.presetCfg.rcParams.lookaheadDepth = 0;
    preset.presetCfg.rcParams.zeroReorderDelay = 1;
    preset.presetCfg.encodeCodecConfig.h264Config.repeatSPSPPS = 1;
    preset.presetCfg.encodeCodecConfig.h264Config.idrPeriod = preset.presetCfg.gopLength;
    preset.presetCfg.encodeCodecConfig.h264Config.chromaFormatIDC = 1;
    preset.presetCfg.encodeCodecConfig.h264Config.h264VUIParameters.videoSignalTypePresentFlag = 1;
    preset.presetCfg.encodeCodecConfig.h264Config.h264VUIParameters.videoFormat = NV_ENC_VUI_VIDEO_FORMAT_UNSPECIFIED;
    preset.presetCfg.encodeCodecConfig.h264Config.h264VUIParameters.videoFullRangeFlag = 0;
    preset.presetCfg.encodeCodecConfig.h264Config.h264VUIParameters.colourDescriptionPresentFlag = 1;
    preset.presetCfg.encodeCodecConfig.h264Config.h264VUIParameters.colourPrimaries = NV_ENC_VUI_COLOR_PRIMARIES_BT709;
    preset.presetCfg.encodeCodecConfig.h264Config.h264VUIParameters.transferCharacteristics = NV_ENC_VUI_TRANSFER_CHARACTERISTIC_BT709;
    preset.presetCfg.encodeCodecConfig.h264Config.h264VUIParameters.colourMatrix = NV_ENC_VUI_MATRIX_COEFFS_BT709;

    NV_ENC_INITIALIZE_PARAMS init;
    memset(&init, 0, sizeof(init));
    init.version = NV_ENC_INITIALIZE_PARAMS_VER;
    init.encodeGUID = NV_ENC_CODEC_H264_GUID;
    init.presetGUID = NV_ENC_PRESET_P2_GUID;
    init.encodeWidth = (uint32_t)width;
    init.encodeHeight = (uint32_t)height;
    init.darWidth = (uint32_t)width;
    init.darHeight = (uint32_t)height;
    init.frameRateNum = (uint32_t)fps;
    init.frameRateDen = 1;
    init.enablePTD = 1;
    init.encodeConfig = &preset.presetCfg;
    init.tuningInfo = NV_ENC_TUNING_INFO_LOW_LATENCY;
    if (enc->api.nvEncInitializeEncoder(enc->encoder, &init) != NV_ENC_SUCCESS) {
        set_err(err, err_len, "NVENC initialize failed");
        goto fail;
    }

    NV_ENC_CREATE_BITSTREAM_BUFFER bits;
    memset(&bits, 0, sizeof(bits));
    bits.version = NV_ENC_CREATE_BITSTREAM_BUFFER_VER;
    if (enc->api.nvEncCreateBitstreamBuffer(enc->encoder, &bits) != NV_ENC_SUCCESS) {
        set_err(err, err_len, "NVENC bitstream buffer failed");
        goto fail;
    }
    enc->bitstream = bits.bitstreamBuffer;

    if (enc->driver.cuStreamCreate)
        enc->driver.cuStreamCreate(&enc->stream, 1);

    for (int slot = 0; slot < 2; slot++) {
        size_t pitch = 0;
        if (enc->driver.cuMemAllocPitch(&enc->nv12[slot], &pitch, (size_t)width, (size_t)height + (size_t)height / 2u, 16) != 0) {
            set_err(err, err_len, "CUDA NV12 allocation failed");
            goto fail;
        }
        if (slot == 0)
            enc->pitch = pitch;
        else if (pitch != enc->pitch) {
            set_err(err, err_len, "CUDA NV12 pitch mismatch");
            goto fail;
        }
        if (register_buffer(enc, slot, err, err_len) != 0)
            goto fail;
    }

    *encoder = enc;
    return 0;

fail:
    novolis_scene_nvenc_close(enc);
    return 1;
}

API int novolis_scene_nvenc_copy(void* encoder, unsigned int gl_texture, int slot, char* err, int err_len)
{
    Encoder* enc = (Encoder*)encoder;
    if (!enc || gl_texture == 0 || slot < 0 || slot > 1) {
        set_err(err, err_len, "NVENC copy received an invalid frame");
        return 1;
    }

    if (enc->driver.cuCtxSetCurrent)
        enc->driver.cuCtxSetCurrent(enc->cuda);
    if (ensure_texture(enc, slot, gl_texture, err, err_len) != 0)
        return 1;

    if (enc->driver.cuGraphicsMapResources(1, &enc->graphics[slot], enc->stream) != 0) {
        set_err(err, err_len, "CUDA map of the NV12 texture failed");
        return 1;
    }

    CUarray array = NULL;
    int copyFailed = enc->driver.cuGraphicsSubResourceGetMappedArray(&array, enc->graphics[slot], 0, 0) != 0 ||
        copy_packed(enc, slot, array) != 0;
    if (enc->stream && enc->driver.cuStreamSynchronize)
        copyFailed = enc->driver.cuStreamSynchronize(enc->stream) != 0 || copyFailed;
    enc->driver.cuGraphicsUnmapResources(1, &enc->graphics[slot], enc->stream);
    if (copyFailed) {
        set_err(err, err_len, "CUDA copy from the NV12 texture failed");
        return 1;
    }

    return 0;
}

API int novolis_scene_nvenc_encode(void* encoder, int slot, const uint8_t** packet, int* packet_size, char* err, int err_len)
{
    Encoder* enc = (Encoder*)encoder;
    if (!enc || !packet || !packet_size || slot < 0 || slot > 1) {
        set_err(err, err_len, "NVENC encode received an invalid frame");
        return 1;
    }

    if (enc->driver.cuCtxSetCurrent)
        enc->driver.cuCtxSetCurrent(enc->cuda);
    if (enc->mapped) {
        enc->api.nvEncUnmapInputResource(enc->encoder, enc->mapped);
        enc->mapped = NULL;
    }

    NV_ENC_MAP_INPUT_RESOURCE map;
    memset(&map, 0, sizeof(map));
    map.version = NV_ENC_MAP_INPUT_RESOURCE_VER;
    map.registeredResource = enc->registered[slot];
    if (enc->api.nvEncMapInputResource(enc->encoder, &map) != NV_ENC_SUCCESS) {
        set_err(err, err_len, "NVENC map input failed");
        return 1;
    }
    enc->mapped = map.mappedResource;
    enc->mappedSlot = slot;
    enc->frame++;
    return submit(enc, 0, packet, packet_size, err, err_len);
}

API int novolis_scene_nvenc_flush(void* encoder, const uint8_t** packet, int* packet_size, char* err, int err_len)
{
    Encoder* enc = (Encoder*)encoder;
    if (!enc || !packet || !packet_size) {
        set_err(err, err_len, "NVENC flush received an invalid encoder");
        return 1;
    }

    *packet = NULL;
    *packet_size = 0;
    if (enc->mapped) {
        enc->api.nvEncUnmapInputResource(enc->encoder, enc->mapped);
        enc->mapped = NULL;
    }

    return 0;
}

API void novolis_scene_nvenc_close(void* encoder)
{
    Encoder* enc = (Encoder*)encoder;
    if (!enc)
        return;

    if (enc->encoder) {
        if (enc->mapped && enc->api.nvEncUnmapInputResource)
            enc->api.nvEncUnmapInputResource(enc->encoder, enc->mapped);
        if (enc->api.nvEncUnregisterResource) {
            if (enc->registered[0])
                enc->api.nvEncUnregisterResource(enc->encoder, enc->registered[0]);
            if (enc->registered[1])
                enc->api.nvEncUnregisterResource(enc->encoder, enc->registered[1]);
        }
        if (enc->bitstream && enc->api.nvEncDestroyBitstreamBuffer)
            enc->api.nvEncDestroyBitstreamBuffer(enc->encoder, enc->bitstream);
        if (enc->api.nvEncDestroyEncoder)
            enc->api.nvEncDestroyEncoder(enc->encoder);
    }
    if (enc->graphics[0])
        enc->driver.cuGraphicsUnregisterResource(enc->graphics[0]);
    if (enc->graphics[1])
        enc->driver.cuGraphicsUnregisterResource(enc->graphics[1]);
    if (enc->nv12[0])
        enc->driver.cuMemFree(enc->nv12[0]);
    if (enc->nv12[1])
        enc->driver.cuMemFree(enc->nv12[1]);
    if (enc->stream && enc->driver.cuStreamDestroy)
        enc->driver.cuStreamDestroy(enc->stream);
    if (enc->ownsCuda && enc->cuda && enc->driver.cuCtxDestroy)
        enc->driver.cuCtxDestroy(enc->cuda);

    free(enc->packet);
    unload_driver(&enc->driver);
    free(enc);
}
