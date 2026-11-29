using System.Diagnostics;
using System.Runtime.InteropServices;

namespace IDE_Booster;

public class SystemMonitor
{
    public double CpuLoad { get; private set; }
    public double RamUsedMb { get; private set; }
    public double RamTotalMb { get; private set; }
    public double RamLoad { get; private set; }
    public int ProcessCount { get; private set; }

    private ulong _previousIdle;
    private ulong _previousKernel;
    private ulong _previousUser;
    private bool _hasCpuSample;

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint Low;
        public uint High;

        public ulong ToUInt64()
        {
            return ((ulong)High << 32) | Low;
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private class MEMORYSTATUSEX
    {
        public uint dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>();
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(
        out FILETIME idleTime,
        out FILETIME kernelTime,
        out FILETIME userTime
    );

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(
        [In, Out] MEMORYSTATUSEX buffer
    );

    public void Update()
    {
        UpdateCpu();
        UpdateRam();
        UpdateProcessCount();
    }

    private void UpdateCpu()
    {
        if (!GetSystemTimes(
            out FILETIME idle,
            out FILETIME kernel,
            out FILETIME user))
        {
            return;
        }

        ulong idleValue = idle.ToUInt64();
        ulong kernelValue = kernel.ToUInt64();
        ulong userValue = user.ToUInt64();

        if (_hasCpuSample)
        {
            ulong idleDelta = idleValue - _previousIdle;
            ulong kernelDelta = kernelValue - _previousKernel;
            ulong userDelta = userValue - _previousUser;

            ulong totalDelta = kernelDelta + userDelta;

            if (totalDelta > 0)
            {
                CpuLoad = Math.Clamp(
                    (1.0 - (double)idleDelta / totalDelta) * 100.0,
                    0,
                    100
                );
            }
        }

        _previousIdle = idleValue;
        _previousKernel = kernelValue;
        _previousUser = userValue;
        _hasCpuSample = true;
    }

    private void UpdateRam()
    {
        MEMORYSTATUSEX memory = new();

        if (!GlobalMemoryStatusEx(memory))
            return;

        RamTotalMb = memory.ullTotalPhys / 1024.0 / 1024.0;

        RamUsedMb =
            (memory.ullTotalPhys - memory.ullAvailPhys)
            / 1024.0 / 1024.0;

        RamLoad = memory.dwMemoryLoad;
    }

    private void UpdateProcessCount()
    {
        try
        {
            Process[] processes = Process.GetProcesses();

            ProcessCount = processes.Length;

            foreach (Process process in processes)
                process.Dispose();
        }
        catch
        {

        }
    }
}
