#include <windows.h>
#include <d3d11.h>
#include <dxgi.h>
#include <d2d1.h>
#include <windows.data.pdf.interop.h>
#include <wrl/client.h>
#include <cstring>

using Microsoft::WRL::ComPtr;
#define CHECK_HR(call) do { HRESULT result = (call); if (FAILED(result)) return result; } while (false)

// Render on WARP into a BGRA buffer owned by the managed caller.
extern "C" __declspec(dllexport) HRESULT WINAPI RenderPdfBgra(
    IUnknown* page, UINT width, UINT height, BYTE* pixels, UINT capacity)
{
    if (!page || !pixels || !width || !height || width > 2200 || height > 2200 ||
        capacity < width * height * 4) return E_INVALIDARG;
    ComPtr<ID3D11Device> device;
    ComPtr<ID3D11DeviceContext> context;
    CHECK_HR(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_WARP, nullptr,
        D3D11_CREATE_DEVICE_BGRA_SUPPORT, nullptr, 0, D3D11_SDK_VERSION,
        &device, nullptr, &context));
    ComPtr<IDXGIDevice> dxgi;
    CHECK_HR(device.As(&dxgi));
    ComPtr<IPdfRendererNative> renderer;
    CHECK_HR(PdfCreateRenderer(dxgi.Get(), &renderer));
    D3D11_TEXTURE2D_DESC desc{};
    desc.Width = width; desc.Height = height;
    desc.MipLevels = desc.ArraySize = desc.SampleDesc.Count = 1;
    desc.Format = DXGI_FORMAT_B8G8R8A8_UNORM;
    desc.BindFlags = D3D11_BIND_RENDER_TARGET | D3D11_BIND_SHADER_RESOURCE;
    ComPtr<ID3D11Texture2D> target;
    CHECK_HR(device->CreateTexture2D(&desc, nullptr, &target));
    ComPtr<IDXGISurface> surface;
    CHECK_HR(target.As(&surface));
    PDF_RENDER_PARAMS params{};
    params.DestinationWidth = width; params.DestinationHeight = height;
    params.BackgroundColor = {1, 1, 1, 1};
    params.IgnoreHighContrast = TRUE;
    CHECK_HR(renderer->RenderPageToSurface(page, surface.Get(), {0, 0}, &params));
    desc.Usage = D3D11_USAGE_STAGING; desc.BindFlags = 0;
    desc.CPUAccessFlags = D3D11_CPU_ACCESS_READ;
    ComPtr<ID3D11Texture2D> staging;
    CHECK_HR(device->CreateTexture2D(&desc, nullptr, &staging));
    context->CopyResource(staging.Get(), target.Get());
    D3D11_MAPPED_SUBRESOURCE mapped{};
    CHECK_HR(context->Map(staging.Get(), 0, D3D11_MAP_READ, 0, &mapped));
    for (UINT row = 0; row < height; ++row)
        std::memcpy(pixels + row * width * 4,
            static_cast<const BYTE*>(mapped.pData) + row * mapped.RowPitch, width * 4);
    context->Unmap(staging.Get(), 0);
    return S_OK;
}
