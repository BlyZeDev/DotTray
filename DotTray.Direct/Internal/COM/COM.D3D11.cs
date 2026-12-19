namespace DotTray.Direct.Internal.COM;

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("db6f6ddb-ac77-4e88-8253-819df9bbf140")]
internal partial interface ID3D11Device
{
    void CreateBuffer_Unbound();
    void CreateTexture1D_Unbound();
    void CreateTexture2D_Unbound();
    void CreateTexture3D_Unbound();
    void CreateShaderResourceView_Unbound();
    void CreateUnorderedAccessView_Unbound();
    void CreateRenderTargetView_Unbound();
    void CreateDepthStencilView_Unbound();
    void CreateInputLayout_Unbound();
    void CreateVertexShader_Unbound();
    void CreateGeometryShader_Unbound();
    void CreateGeometryShaderWithStreamOutput_Unbound();
    void CreatePixelShader_Unbound();
    void CreateHullShader_Unbound();
    void CreateDomainShader_Unbound();
    void CreateComputeShader_Unbound();
    void CreateClassLinkage_Unbound();
    void CreateBlendState_Unbound();
    void CreateDepthStencilState_Unbound();
    void CreateRasterizerState_Unbound();
    void CreateSamplerState_Unbound();
    void CreateQuery_Unbound();
    void CreatePredicate_Unbound();
    void CreateCounter_Unbound();
    void CreateDeferredContext_Unbound();
    void OpenSharedResource_Unbound();
    void CheckFormatSupport_Unbound();
    void CheckMultisampleQualityLevels_Unbound();
    void CheckCounterInfo_Unbound();
    void CheckCounter_Unbound();
    void CheckFeatureSupport_Unbound();
    void GetPrivateData_Unbound();
    void SetPrivateData_Unbound();
    void SetPrivateDataInterface_Unbound();
    void GetFeatureLevel_Unbound();
    void GetCreationFlags_Unbound();

    [PreserveSig]
    int GetDeviceRemovedReason();
}