using System.Collections.ObjectModel;

namespace PowerSettingsExplorer.Models
{
    // 电源方案
    public class PowerScheme
    {
        // 方案的唯一标识符（GUID）
        private Guid _guid;

        // 方案的用户友好名称
        private string _friendlyName = "";

        /// <summary>
        /// 电源方案的唯一标识符。
        /// </summary>
        public Guid Guid
        {
            get => _guid;
            set => _guid = value;
        }

        /// <summary>
        /// 电源方案的显示名称。
        /// </summary>
        public string FriendlyName
        {
            get => _friendlyName;
            set => _friendlyName = value;
        }
    }

    // 子组
    public class PowerSubGroup
    {
        // 子组的唯一标识符（GUID）
        private Guid _guid;

        // 子组的用户友好名称
        private string _friendlyName = "";

        // 子组的描述信息
        private string _description = "";

        /// <summary>
        /// 子组的唯一标识符。
        /// </summary>
        public Guid Guid
        {
            get => _guid;
            set => _guid = value;
        }

        /// <summary>
        /// 子组的显示名称。
        /// </summary>
        public string FriendlyName
        {
            get => _friendlyName;
            set => _friendlyName = value;
        }

        /// <summary>
        /// 子组的描述信息。
        /// </summary>
        public string Description
        {
            get => _description;
            set => _description = value;
        }

        /// <summary>XAML 用 DataTrigger 区分节点类型时用到。</summary>
        public bool IsGroup => true;

        /// <summary>
        /// 该子组下包含的设置项集合。
        /// </summary>
        public ObservableCollection<PowerSetting> Settings { get; } = new();
    }

    // 设置项
    public class PowerSetting
    {
        // 设置项的唯一标识符（GUID）
        private Guid _guid;

        // 所属子组的唯一标识符（GUID）
        private Guid _subGroupGuid;

        // 设置项的用户友好名称
        private string _friendlyName = "";

        // 设置项的描述信息
        private string _description = "";

        // 设置项的单位
        private string _units = "";

        // 缓存离散值的判断结果，避免每次访问 HasDiscreteValues 都遍历集合
        private bool? _hasDiscreteValuesCache;

        // 缓存范围值的判断结果，避免重复计算
        private bool? _hasRangeValuesCache;

        // 缓存范围显示文本，避免每次访问 RangeDisplay 都重新拼接字符串
        private string? _rangeDisplayCache;

        // 标识

        /// <summary>
        /// 设置项的唯一标识符。
        /// </summary>
        public Guid Guid
        {
            get => _guid;
            set => _guid = value;
        }

        /// <summary>
        /// 设置项所属子组的唯一标识符。
        /// </summary>
        public Guid SubGroupGuid
        {
            get => _subGroupGuid;
            set => _subGroupGuid = value;
        }

        // 文本

        /// <summary>
        /// 设置项的显示名称。
        /// </summary>
        public string FriendlyName
        {
            get => _friendlyName;
            set => _friendlyName = value;
        }

        /// <summary>
        /// 设置项的描述信息。
        /// </summary>
        public string Description
        {
            get => _description;
            set => _description = value;
        }

        // 可能值 / 当前值 / 范围

        /// <summary>
        /// 设置项的所有可能值集合（离散值）。
        /// </summary>
        public ObservableCollection<PossibleValue> PossibleValues { get; } = new();

        /// <summary>
        /// 交流电（AC）下的当前值。
        /// </summary>
        public uint AcValue { get; set; }

        /// <summary>
        /// 直流电（DC）下的当前值。
        /// </summary>
        public uint DcValue { get; set; }

        /// <summary>
        /// 设置项允许的最小值。
        /// </summary>
        public uint MinValue { get; set; }

        /// <summary>
        /// 设置项允许的最大值。
        /// </summary>
        public uint MaxValue { get; set; }

        /// <summary>
        /// 设置项的计量单位。
        /// </summary>
        public string Units
        {
            get => _units;
            set
            {
                // 单位变化时使范围显示缓存失效
                if (_units != value)
                {
                    _units = value;
                    _rangeDisplayCache = null;
                }
            }
        }

        /// <summary>XAML 用 DataTrigger 区分节点类型时用到。</summary>
        public bool IsGroup => false;

        /// <summary>描述/可能值/范围/当前值是否已加载过（懒加载标志）。</summary>
        public bool IsDetailLoaded { get; set; }

        // 派生属性

        /// <summary>
        /// 是否包含离散的可能值。
        /// </summary>
        public bool HasDiscreteValues
        {
            get
            {
                // 首次访问时计算并缓存结果
                if (!_hasDiscreteValuesCache.HasValue)
                {
                    _hasDiscreteValuesCache = PossibleValues.Count > 0;
                }
                return _hasDiscreteValuesCache.Value;
            }
        }

        /// <summary>
        /// 是否为范围值（非离散值且最大值大于最小值）。
        /// </summary>
        public bool HasRangeValues
        {
            get
            {
                // 首次访问时计算并缓存结果，依赖 HasDiscreteValues
                if (!_hasRangeValuesCache.HasValue)
                {
                    _hasRangeValuesCache = !HasDiscreteValues && MaxValue > MinValue;
                }
                return _hasRangeValuesCache.Value;
            }
        }

        /// <summary>
        /// 范围值的显示文本，包含单位（若有）。
        /// </summary>
        public string RangeDisplay
        {
            get
            {
                // 首次访问时拼接并缓存显示文本
                if (_rangeDisplayCache == null)
                {
                    if (!HasRangeValues)
                    {
                        _rangeDisplayCache = "";
                    }
                    else
                    {
                        _rangeDisplayCache = string.IsNullOrEmpty(Units)
                            ? $"{MinValue} ~ {MaxValue}"
                            : $"{MinValue} ~ {MaxValue} {Units}";
                    }
                }
                return _rangeDisplayCache;
            }
        }

        /// <summary>
        /// 使离散值相关的缓存失效，在 PossibleValues 集合变化后调用。
        /// </summary>
        public void InvalidateDiscreteValuesCache()
        {
            _hasDiscreteValuesCache = null;
            _hasRangeValuesCache = null;
            _rangeDisplayCache = null;
        }

        /// <summary>
        /// 使范围相关的缓存失效，在 MinValue 或 MaxValue 变化后调用。
        /// </summary>
        public void InvalidateRangeCache()
        {
            _hasRangeValuesCache = null;
            _rangeDisplayCache = null;
        }
    }

    // 可能值
    public class PossibleValue
    {
        // 该可能值的数值
        private uint _value;

        // 该可能值的用户友好名称
        private string _friendlyName = "";

        // 该可能值的描述信息
        private string _description = "";

        /// <summary>
        /// 可能值的数值。
        /// </summary>
        public uint Value
        {
            get => _value;
            set => _value = value;
        }

        /// <summary>
        /// 可能值的显示名称。
        /// </summary>
        public string FriendlyName
        {
            get => _friendlyName;
            set => _friendlyName = value;
        }

        /// <summary>
        /// 可能值的描述信息。
        /// </summary>
        public string Description
        {
            get => _description;
            set => _description = value;
        }
    }
}