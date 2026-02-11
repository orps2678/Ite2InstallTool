using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;

namespace ITE2ToolLib
{
    /// <summary>
    /// 支援排序功能的 BindingList，可用於 DataGridView 的欄位標題點擊排序
    /// </summary>
    public class SortableBindingList<T> : BindingList<T>
    {
        private bool _isSorted;
        private PropertyDescriptor _sortProperty;
        private ListSortDirection _sortDirection;

        public SortableBindingList() : base() { }

        public SortableBindingList(IList<T> list) : base(list) { }

        protected override bool SupportsSortingCore => true;

        protected override bool IsSortedCore => _isSorted;

        protected override PropertyDescriptor SortPropertyCore => _sortProperty;

        protected override ListSortDirection SortDirectionCore => _sortDirection;

        protected override void ApplySortCore(PropertyDescriptor prop, ListSortDirection direction)
        {
            _sortProperty = prop;
            _sortDirection = direction;

            if (Items is List<T> list)
            {
                list.Sort(new PropertyComparer(prop, direction));
            }

            _isSorted = true;
            OnListChanged(new ListChangedEventArgs(ListChangedType.Reset, -1));
        }

        protected override void RemoveSortCore()
        {
            _isSorted = false;
            _sortProperty = null;
        }

        private class PropertyComparer : IComparer<T>
        {
            private readonly PropertyDescriptor _property;
            private readonly ListSortDirection _direction;

            public PropertyComparer(PropertyDescriptor property, ListSortDirection direction)
            {
                _property = property;
                _direction = direction;
            }

            public int Compare(T x, T y)
            {
                object valueX = _property.GetValue(x);
                object valueY = _property.GetValue(y);

                int result = CompareValues(valueX, valueY);

                return _direction == ListSortDirection.Descending ? -result : result;
            }

            private static int CompareValues(object x, object y)
            {
                if (x == null && y == null) return 0;
                if (x == null) return -1;
                if (y == null) return 1;

                if (x is IComparable comparableX)
                {
                    return comparableX.CompareTo(y);
                }

                // 若不可比較，則使用字串比較
                return string.Compare(x.ToString(), y.ToString(), StringComparison.CurrentCulture);
            }
        }
    }
}
