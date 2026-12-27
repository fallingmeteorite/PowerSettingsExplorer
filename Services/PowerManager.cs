using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Text;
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

        // 离散可选值数量阈值：只要探测到列表里有超过该值数量的项，就不再继续数，
        // 直接走"只取最小/最大/首/末"的快速分支，避免逐项遍历整张表。
        private const uint POSSIBLE_VALUES_LIMIT = 20u;

        // 字符串缓冲区最大字节数
        private const int MAX_STRING_BYTES = 64 * 1024;

        // 缓存的 Guid 结构大小，避免每次枚举都调用 Marshal.SizeOf
        private static readonly uint GuidSize = (uint)Marshal.SizeOf<Guid>();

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
                return Marshal.PtrToStructure<Guid>(ptr);
            }
            finally
            {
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
                uint size = GuidSize;

                uint err = PowerNative.PowerEnumerate(
                    IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
                    PowerNative.ACCESS_SCHEME, index,
                    ref buffer, ref size);

                if (err == ERROR_NO_MORE_ITEMS) break;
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
                uint size = GuidSize;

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
        /// 获取指定设置项的离散可选值。
        /// 只探测到 POSSIBLE_VALUES_LIMIT + 1 个就停止：
        ///   - 不超过阈值：返回完整列表；
        ///   - 超过阈值：不再逐项遍历，只返回两个具体值（首项 / 末项，即最小与最大）。
        /// </summary>
        public static ObservableCollection<PossibleValue> GetPossibleValues(
            Guid subGroupGuid, Guid settingGuid)
        {
            Guid sub = subGroupGuid;
            Guid set = settingGuid;
            var list = new ObservableCollection<PossibleValue>();

            // 只数到阈值+1，超过就停，绝不遍历整张表
            uint probed = ProbePossibleValueCount(sub, set, POSSIBLE_VALUES_LIMIT + 1u);
            if (probed == 0) return list;

            if (probed > POSSIBLE_VALUES_LIMIT)
            {
                // 超限：最小/最大直接取系统记录的 range（O(1)，无需遍历）
                (uint min, uint max) = GetValueRange(sub, set);
                list.Add(new PossibleValue
                {
                    Value = min,
                    FriendlyName = min.ToString(),
                    Description = "最小值（列表过大，未逐项枚举）"
                });
                if (max != min)
                {
                    list.Add(new PossibleValue
                    {
                        Value = max,
                        FriendlyName = max.ToString(),
                        Description = "最大值（列表过大，未逐项枚举）"
                    });
                }
                return list;
            }

            // 阈值内：读取完整列表
            for (uint i = 0; i < probed; i++)
            {
                PossibleValue? v = ReadPossibleValueAt(sub, set, i);
                if (v != null) list.Add(v);
            }

            return list;
        }

        /// <summary>
        /// 获取指定设置项离散可选值的四个展示量：最小值、最大值、列表第一项、列表最后一项。
        /// 不遍历整张表：最小/最大来自 PowerReadValueMin/Max（O(1)），第一项来自索引 0；
        /// 当项数不超过阈值时第四项（末项）来自真实末索引，否则用最大值充当末项。
        /// </summary>
        public static (uint Min, uint Max, uint First, uint Last) GetPossibleValueSummary(
            Guid subGroupGuid, Guid settingGuid)
        {
            Guid sub = subGroupGuid;
            Guid set = settingGuid;

            // O(1) 直接拿到系统记录的最小/最大值
            (uint min, uint max) = GetValueRange(sub, set);

            // 先探测项数，避免在项数为 0 时做多余的读取
            uint probed = ProbePossibleValueCount(sub, set, POSSIBLE_VALUES_LIMIT + 1u);
            if (probed == 0)
            {
                return (min, max, min, max);
            }

            // 第一项：只读索引 0（单点，不遍历）
            PossibleValue? first = ReadPossibleValueAt(sub, set, 0);
            uint firstValue = first?.Value ?? min;

            uint lastValue;
            if (probed > POSSIBLE_VALUES_LIMIT)
            {
                // 列表过大：不去取真实末索引，直接以最大值充当末项
                lastValue = max;
            }
            else
            {
                PossibleValue? last = ReadPossibleValueAt(sub, set, probed - 1);
                lastValue = last?.Value ?? max;
            }

            return (min, max, firstValue, lastValue);
        }

        /// <summary>
        /// 探测离散可选值的项数，但最多只数到 stopAt 个就返回。
        /// 返回值等于 stopAt 时表示"至少有这么多项（已超阈值，不必再数）"；
        /// 小于 stopAt 时为真实项数。逐项只查存在性，不分配字符串缓冲区。
        /// </summary>
        private static uint ProbePossibleValueCount(Guid sub, Guid set, uint stopAt)
        {
            uint count = 0;
            uint index = 0;

            while (index < stopAt)
            {
                uint type = 0;
                uint size = 0;

                uint err = PowerNative.PowerReadPossibleValue(
                    IntPtr.Zero, ref sub, ref set,
                    out type, index, IntPtr.Zero, ref size);

                if (err != ERROR_SUCCESS || size == 0) break;

                count++;
                index++;
            }

            return count;
        }

        /// <summary>
        /// 读取指定索引处的单个离散可选值（数值 + 显示名称 + 描述）。
        /// 读取失败返回 null。
        /// </summary>
        private static PossibleValue? ReadPossibleValueAt(Guid sub, Guid set, uint index)
        {
            uint type = 0;
            uint size = 0;

            uint err = PowerNative.PowerReadPossibleValue(
                IntPtr.Zero, ref sub, ref set,
                out type, index, IntPtr.Zero, ref size);

            if (err != ERROR_SUCCESS || size == 0) return null;
            if (size > MAX_STRING_BYTES) return null;

            IntPtr buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                err = PowerNative.PowerReadPossibleValue(
                    IntPtr.Zero, ref sub, ref set,
                    out type, index, buffer, ref size);
                if (err != ERROR_SUCCESS) return null;

                uint value = size >= 4 ? (uint)Marshal.ReadInt32(buffer) : 0u;
                string friendly = ReadPossibleFriendlyName(sub, set, index);
                string desc = ReadPossibleDescription(sub, set, index);

                return new PossibleValue
                {
                    Value = value,
                    FriendlyName = string.IsNullOrEmpty(friendly) ? value.ToString() : friendly,
                    Description = desc
                };
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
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

        // 默认值读取

        /// <summary>
        /// 读取指定设置在交流电（AC）下的默认值索引。
        /// </summary>
        public static uint ReadDefaultACValueIndex(Guid schemeGuid, Guid subGroupGuid, Guid settingGuid)
        {
            uint err = PowerNative.PowerReadDefaultvalueIndex(
                IntPtr.Zero, ref schemeGuid, ref subGroupGuid, ref settingGuid, out uint value);
            if (err != ERROR_SUCCESS)
                throw new InvalidOperationException($"读取 AC 默认值失败，错误码 {err}");
            return value;
        }

        /// <summary>
        /// 读取指定设置在直流电（DC）下的默认值索引。
        /// </summary>
        public static uint ReadDefaultDCValueIndex(Guid schemeGuid, Guid subGroupGuid, Guid settingGuid)
        {
            uint err = PowerNative.PowerReadDefaultDCValueIndex(
                IntPtr.Zero, ref schemeGuid, ref subGroupGuid, ref settingGuid, out uint value);
            if (err != ERROR_SUCCESS)
                throw new InvalidOperationException($"读取 DC 默认值失败，错误码 {err}");
            return value;
        }

        /// <summary>
        /// 汇总所有电源方案的默认值文本，格式：
        ///   Balanced:  AC=Core  |  DC=Core
        /// </summary>
        public static string BuildDefaultValuesText(Guid subGroupGuid, Guid settingGuid)
        {
            var sb = new StringBuilder();
            try
            {
                // 只解析一次可能值列表，供所有方案复用，避免每个方案都重复枚举
                var possibleValues = GetPossibleValues(subGroupGuid, settingGuid);

                foreach (Guid scheme in EnumerateSchemes())
                {
                    string schemeName = GetSchemeFriendlyName(scheme);
                    if (string.IsNullOrEmpty(schemeName)) schemeName = scheme.ToString();

                    string acText = "?", dcText = "?";
                    try
                    {
                        uint ac = ReadDefaultACValueIndex(scheme, subGroupGuid, settingGuid);
                        acText = ResolveValueName(possibleValues, ac);
                    }
                    catch { }
                    try
                    {
                        uint dc = ReadDefaultDCValueIndex(scheme, subGroupGuid, settingGuid);
                        dcText = ResolveValueName(possibleValues, dc);
                    }
                    catch { }

                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append($"{schemeName}:  AC={acText}  |  DC={dcText}");
                }
            }
            catch { }
            return sb.ToString();
        }

        /// <summary>
        /// 将数值解析为友好的名称（在已获取的可能值列表中查找）。
        /// </summary>
        private static string ResolveValueName(ObservableCollection<PossibleValue> possibleValues, uint value)
        {
            foreach (var pv in possibleValues)
                if (pv.Value == value) return pv.FriendlyName;
            return value.ToString();
        }

        // 字符串读取基础设施

        /// <summary>
        /// 字符串读取回调的委托定义。
        /// </summary>
        private delegate uint ReadStringCallback(IntPtr buffer, ref uint size);

        /// <summary>
        /// 通用的字符串读取方法：先查询所需大小，再分配缓冲区读取内容。
        /// </summary>
        private static string ReadStringInternal(ReadStringCallback call)
        {
            uint size = 0;
            call(IntPtr.Zero, ref size);

            if (size == 0 || size > MAX_STRING_BYTES) return "";

            IntPtr buffer = Marshal.AllocHGlobal((int)size);
            try
            {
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
        /// </summary>
        private static IntPtr AllocGuid(Guid guid)
        {
            IntPtr ptr = Marshal.AllocHGlobal(Marshal.SizeOf<Guid>());
            Marshal.StructureToPtr(guid, ptr, false);
            return ptr;
        }
    }
}