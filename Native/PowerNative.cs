using System;
using System.Runtime.InteropServices;

namespace PowerSettingsExplorer.Native
{
    internal static class PowerNative
    {
        // 访问级别常量：用于 PowerEnumerate 指定枚举类型
        public const uint ACCESS_SCHEME = 16;
        public const uint ACCESS_SUBGROUP = 17;
        public const uint ACCESS_INDIVIDUAL_SETTING = 18;

        // 方案 / 枚举

        /// <summary>
        /// 枚举电源方案、子组或设置项的 GUID。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerEnumerate(
            IntPtr RootPowerKey,
            IntPtr SchemeGuid,
            IntPtr SubGroupOfPowerSettingGuid,
            uint AccessFlags,
            uint Index,
            ref Guid Buffer,
            ref uint BufferSize);

        /// <summary>
        /// 获取当前活动电源方案的 GUID。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerGetActiveScheme(
            IntPtr UserRootPowerKey,
            out IntPtr ActivePolicyGuid);

        /// <summary>
        /// 将指定方案设为当前活动电源方案。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerSetActiveScheme(
            IntPtr UserRootPowerKey,
            ref Guid SchemeGuid);

        // AC / DC 值读写

        /// <summary>
        /// 读取指定设置在交流电（AC）下的当前值索引。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerReadACValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupGuid,
            ref Guid PowerSettingGuid,
            out uint AcValueIndex);

        /// <summary>
        /// 读取指定设置在直流电（DC）下的当前值索引。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerReadDCValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupGuid,
            ref Guid PowerSettingGuid,
            out uint DcValueIndex);

        /// <summary>
        /// 写入指定设置在交流电（AC）下的当前值索引。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerWriteACValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupGuid,
            ref Guid PowerSettingGuid,
            uint AcValueIndex);

        /// <summary>
        /// 写入指定设置在直流电（DC）下的当前值索引。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerWriteDCValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupGuid,
            ref Guid PowerSettingGuid,
            uint DcValueIndex);

        // 【新增】默认值读取

        /// <summary>
        /// 读取指定设置在交流电（AC）下的默认值索引。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerReadDefaultvalueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupGuid,
            ref Guid PowerSettingGuid,
            out uint AcValueIndex);

        /// <summary>
        /// 读取指定设置在直流电（DC）下的默认值索引。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerReadDefaultDCValueIndex(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            ref Guid SubGroupGuid,
            ref Guid PowerSettingGuid,
            out uint DcValueIndex);

        // 名称 / 描述

        /// <summary>
        /// 读取方案、子组或设置项的显示名称。
        /// </summary>
        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        public static extern uint PowerReadFriendlyName(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            IntPtr SubGroupGuid,
            IntPtr PowerSettingGuid,
            IntPtr Buffer,
            ref uint BufferSize);

        /// <summary>
        /// 读取方案、子组或设置项的描述信息。
        /// </summary>
        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        public static extern uint PowerReadDescription(
            IntPtr RootPowerKey,
            ref Guid SchemeGuid,
            IntPtr SubGroupGuid,
            IntPtr PowerSettingGuid,
            IntPtr Buffer,
            ref uint BufferSize);

        // 可能值

        /// <summary>
        /// 读取指定设置项的可能值（按索引）。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerReadPossibleValue(
            IntPtr RootPowerKey,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            out uint Type,
            uint PossibleSettingIndex,
            IntPtr Buffer,
            ref uint BufferSize);

        /// <summary>
        /// 读取指定可能值的显示名称。
        /// </summary>
        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        public static extern uint PowerReadPossibleFriendlyName(
            IntPtr RootPowerKey,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            uint PossibleSettingIndex,
            IntPtr Buffer,
            ref uint BufferSize);

        /// <summary>
        /// 读取指定可能值的描述信息。
        /// </summary>
        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        public static extern uint PowerReadPossibleDescription(
            IntPtr RootPowerKey,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            uint PossibleSettingIndex,
            IntPtr Buffer,
            ref uint BufferSize);

        // 范围型设置：最小/最大值与单位

        /// <summary>
        /// 读取指定设置项允许的最小值。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerReadValueMin(
            IntPtr RootPowerKey,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            out uint ValueMinimum);

        /// <summary>
        /// 读取指定设置项允许的最大值。
        /// </summary>
        [DllImport("powrprof.dll")]
        public static extern uint PowerReadValueMax(
            IntPtr RootPowerKey,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            out uint ValueMaximum);

        /// <summary>
        /// 读取指定设置项的计量单位。
        /// </summary>
        [DllImport("powrprof.dll", CharSet = CharSet.Unicode)]
        public static extern uint PowerReadValueUnitsSpecifier(
            IntPtr RootPowerKey,
            ref Guid SubGroupOfPowerSettingsGuid,
            ref Guid PowerSettingGuid,
            IntPtr Buffer,
            ref uint BufferSize);

        // 内存释放（kernel32）

        /// <summary>
        /// 释放由系统 API 分配的非托管内存。
        /// </summary>
        [DllImport("kernel32.dll")]
        public static extern IntPtr LocalFree(IntPtr hMem);
    }
}