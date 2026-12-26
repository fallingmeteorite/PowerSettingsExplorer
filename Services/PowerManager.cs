using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using PowerSettingsExplorer.Models;
using PowerSettingsExplorer.Native;

namespace PowerSettingsExplorer.Services
{
    internal static class PowerManager
    {
        // 错误码常量：操作成功
        private const uint ERROR_SUCCESS = 0;

        // 错误码常量：没有更多项
        private const uint ERROR_NO_MORE_ITEMS = 259;

        // 枚举上限，防止异常情况下无限循环
        private const int MAX_SCHEMES = 100;
        private const int MAX_SUBGROUPS = 500;
        private const int MAX_SETTINGS = 1000;
        private const int MAX_POSSIBLE_VALUES = 200;

        // 字符串缓冲区最大字节数
        private const int MAX_STRING_BYTES = 64 * 1024;

        // 活动方案 / 方案枚举与切换

        /// <summary>
        /// 获取当前活动电源方案的 GUID。
        /// </summary>
        public static Guid GetActiveSchemeGuid()
        {
            uint err = PowerNative.PowerGetActiveScheme(IntPtr.Zero, out IntPtr ptr);
            if (err != ERROR_SUCCESS || ptr == IntPtr.Zero)
                throw new InvalidOperationException($"PowerGetActiveScheme 失败，错误码 {err}");

            try
            {
                // 将非托管内存中的 GUID 转换为托管 Guid 对象
                return Marshal.PtrToStructure<Guid>(ptr);
            }
            finally
            {
                // 释放系统分配的非托管内存
                PowerNative.LocalFree(ptr);
            }
        }

        /// <summary>枚举系统中所有电源方案（平衡、节能、高性能等）。</summary>
        public static List<Guid> EnumerateSchemes()
        {
            var list = new List<Guid>();
            uint index = 0;

            while (index < MAX_SCHEMES)
            {
                Guid buffer = Guid.Empty;
                uint size = (uint)Marshal.SizeOf<Guid>();

                // 枚举方案时 SchemeGuid 与 SubGroup 都传 IntPtr.Zero
                uint err = PowerNative.PowerEnumerate(
                    IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
                    PowerNative.ACCESS_SCHEME, index,
                    ref buffer, ref size);

                // 没有更多项时退出循环
                if (err == ERROR_NO_MORE_ITEMS) break;
                // 其他错误也退出循环
                if (err != ERROR_SUCCESS) break;

                list.Add(buffer);
                index++;
            }

            return list;
        }

        /// <summary>将指定方案设为当前活动电源方案。</summary>
        public static void SetActiveScheme(Guid schemeGuid)
        {
            uint err = PowerNative.PowerSetActiveScheme(IntPtr.Zero, ref schemeGuid);
            if (err != ERROR_SUCCESS)
                throw new InvalidOperationException($"切换电源方案失败，错误码 {err}");
        }

        // 枚举子组 / 设置

        /// <summary>
        /// 枚举指定电源方案下的所有子组 GUID。
        /// </summary>
        public static List<Guid> EnumerateSubGroups(Guid schemeGuid)
        {
            IntPtr schemePtr = AllocGuid(schemeGuid);
            try
            {
                return EnumerateGuids(
                    schemePtr, IntPtr.Zero,
                    PowerNative.ACCESS_SUBGROUP,
                    MAX_SUBGROUPS);
            }
            finally
            {
                Marshal.FreeHGlobal(schemePtr);
            }
        }

        /// <summary>
        /// 枚举指定方案和子组下的所有设置项 GUID。
        /// </summary>
        public static List<Guid> EnumerateSettings(Guid schemeGuid, Guid subGroupGuid)
        {
            IntPtr schemePtr = AllocGuid(schemeGuid);
            IntPtr subPtr = AllocGuid(subGroupGuid);
            try
            {
                return EnumerateGuids(
                    schemePtr, subPtr,
                    PowerNative.ACCESS_INDIVIDUAL_SETTING,
                    MAX_SETTINGS);
            }
            finally
            {
                Marshal.FreeHGlobal(schemePtr);
                Marshal.FreeHGlobal(subPtr);
            }
        }

        /// <summary>
        /// 通用的 GUID 枚举方法，根据访问标志枚举方案/子组/设置。
        /// </summary>
        private static List<Guid> EnumerateGuids(
            IntPtr schemePtr, IntPtr subPtr, uint accessFlags, int maxCount)
        {
            var list = new List<Guid>();
            uint index = 0;

            while (index < maxCount)
            {
                Guid buffer = Guid.Empty;
                uint size = (uint)Marshal.SizeOf<Guid>();

                uint err = PowerNative.PowerEnumerate(
                    IntPtr.Zero, schemePtr, subPtr,
                    accessFlags, index,
                    ref buffer, ref size);

                if (err == ERROR_NO_MORE_ITEMS) break;
                if (err != ERROR_SUCCESS) break;

                list.Add(buffer);
                index++;
            }

            return list;
        }

        // 名称 / 描述

        /// <summary>
        /// 获取电源方案的显示名称。
        /// </summary>
        public static string GetSchemeFriendlyName(Guid schemeGuid)
        {
            Guid g = schemeGuid;
            return ReadStringInternal(
                (IntPtr buf, ref uint size) =>
                    PowerNative.PowerReadFriendlyName(
                        IntPtr.Zero, ref g, IntPtr.Zero, IntPtr.Zero, buf, ref size));
        }

        /// <summary>
        /// 获取指定作用域（方案/子组/设置项）的显示名称。
        /// </summary>
        public static string GetFriendlyName(Guid schemeGuid, Guid? subGroupGuid, Guid? settingGuid)
        {
            return ReadScopedString(
                schemeGuid, subGroupGuid, settingGuid,
                (ref Guid g, IntPtr sub, IntPtr set, IntPtr buf, ref uint size) =>
                    PowerNative.PowerReadFriendlyName(
                        IntPtr.Zero, ref g, sub, set, buf, ref size));
        }

        /// <summary>
        /// 获取指定作用域（方案/子组/设置项）的描述信息。
        /// </summary>
        public static string GetDescription(Guid schemeGuid, Guid? subGroupGuid, Guid? settingGuid)
        {
            return ReadScopedString(
                schemeGuid, subGroupGuid, settingGuid,
                (ref Guid g, IntPtr sub, IntPtr set, IntPtr buf, ref uint size) =>
                    PowerNative.PowerReadDescription(
                        IntPtr.Zero, ref g, sub, set, buf, ref size));
        }

        /// <summary>
        /// 作用域字符串读取回调的委托定义。
        /// </summary>
        private delegate uint ScopedStringReader(
            ref Guid schemeGuid, IntPtr subGroupPtr, IntPtr settingPtr,
            IntPtr buffer, ref uint size);

        /// <summary>
        /// 通用的作用域字符串读取方法，自动分配和释放子组/设置项的 GUID 指针。
        /// </summary>
        private static string ReadScopedString(
            Guid schemeGuid,
            Guid? subGroupGuid,
            Guid? settingGuid,
            ScopedStringReader reader)
        {
            Guid g = schemeGuid;
            IntPtr subPtr = subGroupGuid.HasValue ? AllocGuid(subGroupGuid.Value) : IntPtr.Zero;
            IntPtr settingPtr = settingGuid.HasValue ? AllocGuid(settingGuid.Value) : IntPtr.Zero;

            try
            {
                return ReadStringInternal(
                    (IntPtr buf, ref uint size) => reader(ref g, subPtr, settingPtr, buf, ref size));
            }
            finally
            {
                if (subPtr != IntPtr.Zero) Marshal.FreeHGlobal(subPtr);
                if (settingPtr != IntPtr.Zero) Marshal.FreeHGlobal(settingPtr);
            }
        }

        // 可能值

        /// <summary>
        /// 获取指定设置项的所有可能值（离散值）列表。
        /// </summary>
        public static ObservableCollection<PossibleValue> GetPossibleValues(
            Guid subGroupGuid, Guid settingGuid)
        {
            var list = new ObservableCollection<PossibleValue>();
            Guid sub = subGroupGuid;
            Guid set = settingGuid;
            uint index = 0;

            while (index < MAX_POSSIBLE_VALUES)
            {
                uint type = 0;
                uint size = 0;

                // 第一次调用获取所需缓冲区大小
                uint err = PowerNative.PowerReadPossibleValue(
                    IntPtr.Zero, ref sub, ref set,
                    out type, index, IntPtr.Zero, ref size);

                if (err != ERROR_SUCCESS || size == 0) break;
                if (size > MAX_STRING_BYTES) break;

                IntPtr buffer = Marshal.AllocHGlobal((int)size);
                try
                {
                    // 第二次调用填充缓冲区数据
                    err = PowerNative.PowerReadPossibleValue(
                        IntPtr.Zero, ref sub, ref set,
                        out type, index, buffer, ref size);
                    if (err != ERROR_SUCCESS) break;

                    // 从缓冲区读取数值
                    uint value = size >= 4 ? (uint)Marshal.ReadInt32(buffer) : 0u;
                    string friendly = ReadPossibleFriendlyName(sub, set, index);
                    string desc = ReadPossibleDescription(sub, set, index);

                    list.Add(new PossibleValue
                    {
                        Value = value,
                        FriendlyName = string.IsNullOrEmpty(friendly) ? value.ToString() : friendly,
                        Description = desc
                    });
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }

                index++;
            }

            return list;
        }

        /// <summary>
        /// 读取指定可能值的显示名称。
        /// </summary>
        private static string ReadPossibleFriendlyName(Guid subGroupGuid, Guid settingGuid, uint index)
        {
            Guid sub = subGroupGuid;
            Guid set = settingGuid;
            return ReadStringInternal(
                (IntPtr buf, ref uint size) =>
                    PowerNative.PowerReadPossibleFriendlyName(
                        IntPtr.Zero, ref sub, ref set, index, buf, ref size));
        }

        /// <summary>
        /// 读取指定可能值的描述信息。
        /// </summary>
        private static string ReadPossibleDescription(Guid subGroupGuid, Guid settingGuid, uint index)
        {
            Guid sub = subGroupGuid;
            Guid set = settingGuid;
            return ReadStringInternal(
                (IntPtr buf, ref uint size) =>
                    PowerNative.PowerReadPossibleDescription(
                        IntPtr.Zero, ref sub, ref set, index, buf, ref size));
        }

        // 范围 / 单位

        /// <summary>
        /// 获取指定设置项的值范围（最小值与最大值）。
        /// </summary>
        public static (uint Min, uint Max) GetValueRange(Guid subGroupGuid, Guid settingGuid)
        {
            Guid sub = subGroupGuid;
            Guid set = settingGuid;
            uint min = 0, max = 0;

            uint errMin = PowerNative.PowerReadValueMin(IntPtr.Zero, ref sub, ref set, out min);
            uint errMax = PowerNative.PowerReadValueMax(IntPtr.Zero, ref sub, ref set, out max);

            // 任一读取失败则返回零范围
            if (errMin != ERROR_SUCCESS || errMax != ERROR_SUCCESS)
                return (0, 0);

            return (min, max);
        }

        /// <summary>
        /// 获取指定设置项的计量单位。
        /// </summary>
        public static string GetValueUnits(Guid subGroupGuid, Guid settingGuid)
        {
            Guid sub = subGroupGuid;
            Guid set = settingGuid;
            return ReadStringInternal(
                (IntPtr buf, ref uint size) =>
                    PowerNative.PowerReadValueUnitsSpecifier(
                        IntPtr.Zero, ref sub, ref set, buf, ref size));
        }

        // AC / DC 值读写

        /// <summary>
        /// 读取指定设置在交流电（AC）下的当前值索引。
        /// </summary>
        public static uint ReadACValueIndex(Guid schemeGuid, Guid subGroupGuid, Guid settingGuid)
        {
            uint err = PowerNative.PowerReadACValueIndex(
                IntPtr.Zero, ref schemeGuid, ref subGroupGuid, ref settingGuid, out uint value);
            if (err != ERROR_SUCCESS)
                throw new InvalidOperationException($"读取 AC 值失败，错误码 {err}");
            return value;
        }

        /// <summary>
        /// 读取指定设置在直流电（DC）下的当前值索引。
        /// </summary>
        public static uint ReadDCValueIndex(Guid schemeGuid, Guid subGroupGuid, Guid settingGuid)
        {
            uint err = PowerNative.PowerReadDCValueIndex(
                IntPtr.Zero, ref schemeGuid, ref subGroupGuid, ref settingGuid, out uint value);
            if (err != ERROR_SUCCESS)
                throw new InvalidOperationException($"读取 DC 值失败，错误码 {err}");
            return value;
        }

        /// <summary>
        /// 写入指定设置在交流电（AC）下的当前值索引。
        /// </summary>
        public static void WriteACValueIndex(Guid schemeGuid, Guid subGroupGuid, Guid settingGuid, uint value)
        {
            uint err = PowerNative.PowerWriteACValueIndex(
                IntPtr.Zero, ref schemeGuid, ref subGroupGuid, ref settingGuid, value);
            if (err != ERROR_SUCCESS)
                throw new InvalidOperationException($"写入 AC 值失败，错误码 {err}");
        }

        /// <summary>
        /// 写入指定设置在直流电（DC）下的当前值索引。
        /// </summary>
        public static void WriteDCValueIndex(Guid schemeGuid, Guid subGroupGuid, Guid settingGuid, uint value)
        {
            uint err = PowerNative.PowerWriteDCValueIndex(
                IntPtr.Zero, ref schemeGuid, ref subGroupGuid, ref settingGuid, value);
            if (err != ERROR_SUCCESS)
                throw new InvalidOperationException($"写入 DC 值失败，错误码 {err}");
        }

        // 字符串读取基础设施

        /// <summary>
        /// 字符串读取回调的委托定义。
        /// </summary>
        private delegate uint ReadStringCallback(IntPtr buffer, ref uint size);

        /// <summary>
        /// 通用的字符串读取方法：先查询所需大小，再分配缓冲区读取内容。
        /// 使用两次调用模式（第一次获取大小，第二次填充数据）。
        /// </summary>
        private static string ReadStringInternal(ReadStringCallback call)
        {
            uint size = 0;
            // 第一次调用：查询所需缓冲区大小
            call(IntPtr.Zero, ref size);

            // 大小无效或超出上限时返回空字符串
            if (size == 0 || size > MAX_STRING_BYTES) return "";

            IntPtr buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                // 第二次调用：填充缓冲区
                uint err = call(buffer, ref size);
                return err == ERROR_SUCCESS ? Marshal.PtrToStringUni(buffer) ?? "" : "";
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        // 内存辅助

        /// <summary>
        /// 在非托管内存中分配一个 GUID 并写入指定值，返回指针。
        /// 调用方负责使用 Marshal.FreeHGlobal 释放。
        /// </summary>
        private static IntPtr AllocGuid(Guid guid)
        {
            IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<Guid>());
            Marshal.StructureToPtr(guid, ptr, false);
            return ptr;
        }
    }
}