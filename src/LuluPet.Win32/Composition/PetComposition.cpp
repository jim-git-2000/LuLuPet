// x64 DirectComposition bridge. All exports run on the window thread. The compositor owns
// the repeating tracks after Commit; there is no render loop or worker thread in this DLL.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <d3d11.h>
#include <dcomp.h>
#include <wrl/client.h>
#include <memory>
#include <new>

using Microsoft::WRL::ComPtr;

#define API extern "C" __declspec(dllexport)
#define CHECK(call) do { const HRESULT result_ = (call); if (FAILED(result_)) return result_; } while (false)

struct Scene
{
    ComPtr<ID3D11DeviceContext> context;
    ComPtr<IDCompositionDevice> device;
    ComPtr<IDCompositionTarget> target;
    ComPtr<IDCompositionVisual> root;
    ComPtr<IDCompositionEffectGroup> opacity;
};

// Row-major Matrix3x2 followed by opacity. Matches LuluPet.Core.Animation.LayerPose.
struct Pose { float value[7]; };
static_assert(sizeof(Pose) == 28);

API HRESULT WINAPI CreateScene(HWND window, BOOL software, Scene** output)
{
    if (!window || !output) return E_INVALIDARG;
    *output = nullptr;
    std::unique_ptr<Scene> scene(new (std::nothrow) Scene);
    if (!scene) return E_OUTOFMEMORY;

    ComPtr<ID3D11Device> d3d;
    const auto driver = software ? D3D_DRIVER_TYPE_WARP : D3D_DRIVER_TYPE_HARDWARE;
    CHECK(D3D11CreateDevice(nullptr, driver, nullptr,
        D3D11_CREATE_DEVICE_BGRA_SUPPORT, nullptr, 0, D3D11_SDK_VERSION,
        &d3d, nullptr, &scene->context));
    ComPtr<IDXGIDevice> dxgi;
    CHECK(d3d.As(&dxgi));
    CHECK(DCompositionCreateDevice(dxgi.Get(), IID_PPV_ARGS(&scene->device)));
    CHECK(scene->device->CreateTargetForHwnd(window, TRUE, &scene->target));
    CHECK(scene->device->CreateVisual(&scene->root));
    CHECK(scene->device->CreateEffectGroup(&scene->opacity));
    CHECK(scene->root->SetEffect(scene->opacity.Get()));
    CHECK(scene->target->SetRoot(scene->root.Get()));
    *output = scene.release();
    return S_OK;
}

static HRESULT Upload(Scene* scene, IDCompositionVisual* visual,
    const BYTE* pixels, UINT width, UINT height)
{
    ComPtr<IDCompositionSurface> surface;
    CHECK(scene->device->CreateSurface(width, height, DXGI_FORMAT_B8G8R8A8_UNORM,
        DXGI_ALPHA_MODE_PREMULTIPLIED, &surface));
    POINT offset{};
    ComPtr<IDXGISurface> region;
    CHECK(surface->BeginDraw(nullptr, IID_PPV_ARGS(&region), &offset));
    ComPtr<ID3D11Texture2D> texture;
    const HRESULT query = region.As(&texture);
    if (SUCCEEDED(query))
    {
        // A new surface may be a subrectangle of a larger compositor atlas.
        const UINT x = static_cast<UINT>(offset.x), y = static_cast<UINT>(offset.y);
        const D3D11_BOX box{ x, y, 0, x + width, y + height, 1 };
        scene->context->UpdateSubresource(texture.Get(), 0, &box, pixels, width * 4, 0);
    }
    texture.Reset();
    region.Reset();
    CHECK(surface->EndDraw());
    CHECK(query);
    return visual->SetContent(surface.Get());
}

// Constant channels need no clocks. Linear segments include the seam back to sample zero.
static HRESULT MakeTrack(Scene* scene, const Pose* samples, int count, double seconds,
    int channel, ComPtr<IDCompositionAnimation>& clock)
{
    bool constant = true;
    for (int i = 1; i < count; ++i)
        if (samples[i].value[channel] != samples[0].value[channel]) { constant = false; break; }
    if (constant) return S_OK;

    CHECK(scene->device->CreateAnimation(&clock));
    const double step = seconds / count;
    for (int i = 0; i < count; ++i)
    {
        const float from = samples[i].value[channel];
        const float to = samples[(i + 1) % count].value[channel];
        if (i > 0 && from == to && samples[i - 1].value[channel] == from) continue;
        CHECK(clock->AddCubic(i * step, from, static_cast<float>((to - from) / step), 0, 0));
    }
    return clock->AddRepeat(seconds, seconds);
}

API HRESULT WINAPI AddLayer(Scene* scene, const BYTE* pixels, UINT width, UINT height,
    const Pose* samples, int count, double seconds)
{
    if (!scene || !pixels || !samples || !width || !height || count < 2 || seconds <= 0)
        return E_INVALIDARG;
    ComPtr<IDCompositionVisual> visual;
    CHECK(scene->device->CreateVisual(&visual));
    CHECK(Upload(scene, visual.Get(), pixels, width, height));
    ComPtr<IDCompositionMatrixTransform> transform;
    CHECK(scene->device->CreateMatrixTransform(&transform));
    for (int i = 0; i < 6; ++i)
    {
        ComPtr<IDCompositionAnimation> clock;
        CHECK(MakeTrack(scene, samples, count, seconds, i, clock));
        if (clock)
            CHECK(transform->SetMatrixElement(i / 2, i % 2, clock.Get()));
        else
            CHECK(transform->SetMatrixElement(i / 2, i % 2, samples[0].value[i]));
    }
    CHECK(visual->SetTransform(transform.Get()));

    ComPtr<IDCompositionAnimation> alpha;
    CHECK(MakeTrack(scene, samples, count, seconds, 6, alpha));
    if (alpha || samples[0].value[6] != 1)
    {
        ComPtr<IDCompositionEffectGroup> effect;
        CHECK(scene->device->CreateEffectGroup(&effect));
        if (alpha) CHECK(effect->SetOpacity(alpha.Get()));
        else CHECK(effect->SetOpacity(samples[0].value[6]));
        CHECK(visual->SetEffect(effect.Get()));
    }
    // With a null reference, FALSE places the new child above all its siblings.
    return scene->root->AddVisual(visual.Get(), FALSE, nullptr);
}

API HRESULT WINAPI ClearLayers(Scene* scene)
{
    return scene->root->RemoveAllVisuals();
}

API HRESULT WINAPI PresentScene(Scene* scene, float x, float y, float scaleX, float scaleY, float alpha)
{
    const D2D_MATRIX_3X2_F matrix{scaleX, 0, 0, scaleY, x, y};
    CHECK(scene->root->SetTransform(matrix));
    CHECK(scene->opacity->SetOpacity(alpha));
    return scene->device->Commit();
}

API BOOL WINAPI IsSceneValid(Scene* scene)
{
    BOOL valid = FALSE;
    return SUCCEEDED(scene->device->CheckDeviceState(&valid)) && valid;
}

API void WINAPI DestroyScene(Scene* scene)
{
    if (!scene) return;
    scene->target->SetRoot(nullptr);
    scene->device->Commit();
    delete scene;
}
