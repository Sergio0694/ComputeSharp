using System;
using System.Runtime.InteropServices;
using ComputeSharp.Win32;

namespace ComputeSharp.Graphics.Helpers;

/// <summary>
/// The vtable for <see cref="DeviceHelper.IDXGIFactory4As6Backcompat"/>, matching the layout of <see cref="IDXGIFactory6"/>.
/// </summary>
/// <remarks>
/// All slots that are not implemented are intentionally left as <see langword="null"/>, so that calling them will fail fast.
/// They are still typed as function pointers, as ILC cannot pre-initialize vtable types containing other pointer fields.
/// </remarks>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct IDXGIFactory4As6BackcompatVftbl
{
    public delegate* unmanaged[MemberFunction]<void> QueryInterface;
    public delegate* unmanaged[MemberFunction]<void> AddRef;
    public delegate* unmanaged[MemberFunction]<DeviceHelper.IDXGIFactory4As6Backcompat*, uint> Release;
    public delegate* unmanaged[MemberFunction]<void> SetPrivateData;
    public delegate* unmanaged[MemberFunction]<void> SetPrivateDataInterface;
    public delegate* unmanaged[MemberFunction]<void> GetPrivateData;
    public delegate* unmanaged[MemberFunction]<void> GetParent;
    public delegate* unmanaged[MemberFunction]<DeviceHelper.IDXGIFactory4As6Backcompat*, uint, IDXGIAdapter**, int> EnumAdapters;
    public delegate* unmanaged[MemberFunction]<void> MakeWindowAssociation;
    public delegate* unmanaged[MemberFunction]<void> GetWindowAssociation;
    public delegate* unmanaged[MemberFunction]<void> CreateSwapChain;
    public delegate* unmanaged[MemberFunction]<void> CreateSoftwareAdapter;
    public delegate* unmanaged[MemberFunction]<void> EnumAdapters1;
    public delegate* unmanaged[MemberFunction]<void> IsCurrent;
    public delegate* unmanaged[MemberFunction]<void> IsWindowedStereoEnabled;
    public delegate* unmanaged[MemberFunction]<void> CreateSwapChainForHwnd;
    public delegate* unmanaged[MemberFunction]<void> CreateSwapChainForCoreWindow;
    public delegate* unmanaged[MemberFunction]<void> GetSharedResourceAdapterLuid;
    public delegate* unmanaged[MemberFunction]<void> RegisterStereoStatusWindow;
    public delegate* unmanaged[MemberFunction]<void> RegisterStereoStatusEvent;
    public delegate* unmanaged[MemberFunction]<void> UnregisterStereoStatus;
    public delegate* unmanaged[MemberFunction]<void> RegisterOcclusionStatusWindow;
    public delegate* unmanaged[MemberFunction]<void> RegisterOcclusionStatusEvent;
    public delegate* unmanaged[MemberFunction]<void> UnregisterOcclusionStatus;
    public delegate* unmanaged[MemberFunction]<void> CreateSwapChainForComposition;
    public delegate* unmanaged[MemberFunction]<void> GetCreationFlags;
    public delegate* unmanaged[MemberFunction]<void> EnumAdapterByLuid;
    public delegate* unmanaged[MemberFunction]<DeviceHelper.IDXGIFactory4As6Backcompat*, Guid*, void**, int> EnumWarpAdapter;
    public delegate* unmanaged[MemberFunction]<void> CheckFeatureSupport;
    public delegate* unmanaged[MemberFunction]<DeviceHelper.IDXGIFactory4As6Backcompat*, uint, DXGI_GPU_PREFERENCE, Guid*, void**, int> EnumAdapterByGpuPreference;
}