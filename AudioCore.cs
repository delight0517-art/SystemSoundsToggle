using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SystemSoundsToggle
{
    public struct SystemSoundsStatus
    {
        public bool Found;
        public bool IsMuted;
        public float Volume;
    }

    public static class AudioCore
    {
        private static readonly Guid AppEventContext = new Guid("B1C2D3E4-5566-7788-99AA-BBCCDDEEFF01");
        private const int DATA_FLOW_RENDER = 0;
        private const int DEVICE_STATE_ACTIVE = 1;
        private const int CLSCTX_ALL = 23;

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom { }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
        }

        [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out int pcDevices);
            [PreserveSig] int Item(int nDevice, out IMMDevice ppDevice);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            [PreserveSig] int GetAudioSessionControl(IntPtr AudioSessionGuid, int StreamFlags, out IntPtr SessionControl);
            [PreserveSig] int GetSimpleAudioVolume(IntPtr AudioSessionGuid, int StreamFlags, out IntPtr AudioVolume);
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum);
        }

        [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            [PreserveSig] int GetCount(out int SessionCount);
            [PreserveSig] int GetSession(int SessionCount, out IAudioSessionControl Session);
        }

        [Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl
        {
            [PreserveSig] int GetState(out int pRetVal);
            [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
            [PreserveSig] int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
            [PreserveSig] int GetGroupingParam(out Guid pRetVal);
            [PreserveSig] int SetGroupingParam(ref Guid Override, ref Guid EventContext);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr NewNotifications);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr NewNotifications);
        }

        [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            [PreserveSig] int GetState(out int pRetVal);
            [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
            [PreserveSig] int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);
            [PreserveSig] int GetGroupingParam(out Guid pRetVal);
            [PreserveSig] int SetGroupingParam(ref Guid Override, ref Guid EventContext);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr NewNotifications);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr NewNotifications);
            [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int GetProcessId(out int pRetVal);
            [PreserveSig] int IsSystemSoundsSession();
        }

        [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            [PreserveSig] int SetMasterVolume(float fLevel, ref Guid EventContext);
            [PreserveSig] int GetMasterVolume(out float pfLevel);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid EventContext);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        }

        /// <summary>
        /// Defense-in-depth check: only returns true for the Windows System Sounds session,
        /// never for real application processes.
        /// </summary>
        private static bool IsVerifiedSystemSounds(IAudioSessionControl2 ctrl2)
        {
            if (ctrl2 == null) return false;
            if (ctrl2.IsSystemSoundsSession() != 0) return false;

            int pid = -1;
            ctrl2.GetProcessId(out pid);
            if (pid == 0) return true;

            string sid = null;
            ctrl2.GetSessionIdentifier(out sid);
            if (!string.IsNullOrEmpty(sid) && sid.IndexOf("#%b", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return false;
        }

        private static void ForEachSession(Action<IAudioSessionControl2, ISimpleAudioVolume, bool> action)
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDeviceCollection devices = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                if (enumerator.EnumAudioEndpoints(DATA_FLOW_RENDER, DEVICE_STATE_ACTIVE, out devices) != 0 || devices == null)
                    return;

                int devCount = 0;
                devices.GetCount(out devCount);
                Guid iidMgr = typeof(IAudioSessionManager2).GUID;

                for (int d = 0; d < devCount; d++)
                {
                    IMMDevice dev = null;
                    IAudioSessionManager2 mgr = null;
                    IAudioSessionEnumerator sessEnum = null;
                    try
                    {
                        if (devices.Item(d, out dev) != 0 || dev == null) continue;
                        object mgrObj;
                        if (dev.Activate(ref iidMgr, CLSCTX_ALL, IntPtr.Zero, out mgrObj) != 0 || mgrObj == null) continue;
                        mgr = (IAudioSessionManager2)mgrObj;
                        if (mgr.GetSessionEnumerator(out sessEnum) != 0 || sessEnum == null) continue;

                        int sessCount = 0;
                        sessEnum.GetCount(out sessCount);
                        for (int s = 0; s < sessCount; s++)
                        {
                            IAudioSessionControl ctrl = null;
                            try
                            {
                                if (sessEnum.GetSession(s, out ctrl) != 0 || ctrl == null) continue;
                                var ctrl2 = ctrl as IAudioSessionControl2;
                                var vol = ctrl as ISimpleAudioVolume;
                                if (ctrl2 != null && vol != null)
                                {
                                    bool isSys = IsVerifiedSystemSounds(ctrl2);
                                    action(ctrl2, vol, isSys);
                                }
                            }
                            finally
                            {
                                if (ctrl != null) Marshal.ReleaseComObject(ctrl);
                            }
                        }
                    }
                    finally
                    {
                        if (sessEnum != null) Marshal.ReleaseComObject(sessEnum);
                        if (mgr != null) Marshal.ReleaseComObject(mgr);
                        if (dev != null) Marshal.ReleaseComObject(dev);
                    }
                }
            }
            finally
            {
                if (devices != null) Marshal.ReleaseComObject(devices);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
        }

        public static SystemSoundsStatus GetSystemSoundsStatus()
        {
            var result = new SystemSoundsStatus { Found = false, IsMuted = false, Volume = 1.0f };
            ForEachSession((ctrl2, vol, isSys) =>
            {
                if (!isSys) return;
                bool muted;
                float level;
                if (vol.GetMute(out muted) == 0 && vol.GetMasterVolume(out level) == 0)
                {
                    result.Found = true;
                    result.IsMuted = muted || level < 0.01f;
                    result.Volume = level;
                }
            });
            return result;
        }

        public static void SetSystemSoundsMute(bool mute)
        {
            Guid ctx = AppEventContext;
            ForEachSession((ctrl2, vol, isSys) =>
            {
                if (!isSys) return;
                vol.SetMute(mute, ref ctx);
                if (!mute)
                {
                    float level;
                    if (vol.GetMasterVolume(out level) == 0 && level < 0.05f)
                    {
                        vol.SetMasterVolume(1.0f, ref ctx);
                    }
                }
            });
        }

        public static int RestoreAllOtherApps()
        {
            int restored = 0;
            Guid ctx = AppEventContext;
            ForEachSession((ctrl2, vol, isSys) =>
            {
                if (isSys) return;
                bool muted;
                float level;
                bool changed = false;
                if (vol.GetMute(out muted) == 0 && muted)
                {
                    vol.SetMute(false, ref ctx);
                    changed = true;
                }
                if (vol.GetMasterVolume(out level) == 0 && level < 0.01f)
                {
                    vol.SetMasterVolume(1.0f, ref ctx);
                    changed = true;
                }
                if (changed) restored++;
            });
            return restored;
        }
    }
}
