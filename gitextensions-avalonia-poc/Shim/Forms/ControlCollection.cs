using System.Collections;
using System.Windows.Forms.Layout;

namespace System.Windows.Forms;

public partial class Control
{
    public class ControlCollection : ArrangedElementCollection, IList, ICloneable
    {
        public ControlCollection(Control owner) { Owner = owner; }
        public Control Owner { get; }

        public new virtual Control this[int index] => (Control)InnerList[index];
        public virtual Control? this[string? key] => key is null ? null : InnerList.Cast<Control>().FirstOrDefault(c => string.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase));

        public virtual void Add(Control? value)
        {
            if (value is null) return;
            if (value._parent == Owner)
            {
                // Re-adding an existing child moves it to the end of the z-order.
                InnerList.Remove(value);
                InnerList.Add(value);
                Owner.OnChildrenChanged();
                return;
            }
            value._parent?.Controls.Remove(value);
            InnerList.Add(value);
            value.SetParentInternal(Owner);
            value.RaiseInitLayout();
            Owner.OnChildrenChanged();
            Owner.RaiseControlAdded(value);
            Owner.PerformLayout(value, "Parent");
        }

        public virtual void AddRange(params Control[] controls)
        {
            Owner.SuspendLayout();
            try { foreach (Control c in controls) Add(c); }
            finally { Owner.ResumeLayout(true); }
        }

        public virtual void Remove(Control? value)
        {
            if (value is null || !InnerList.Contains(value)) return;
            InnerList.Remove(value);
            value.SetParentInternal(null);
            Owner.OnChildrenChanged();
            Owner.RaiseControlRemoved(value);
            Owner.PerformLayout(value, "Parent");
        }

        public void RemoveAt(int index) => Remove(this[index]);
        public virtual void RemoveByKey(string? key) => Remove(this[key]);

        public virtual void Clear()
        {
            Owner.SuspendLayout();
            try { foreach (Control c in InnerList.Cast<Control>().ToArray()) Remove(c); }
            finally { Owner.ResumeLayout(true); }
        }

        public bool Contains(Control? control) => control is not null && InnerList.Contains(control);
        public virtual bool ContainsKey(string? key) => this[key] is not null;
        public int IndexOf(Control? control) => control is null ? -1 : InnerList.IndexOf(control);
        public virtual int IndexOfKey(string? key) => this[key] is { } c ? IndexOf(c) : -1;
        public int GetChildIndex(Control child) => GetChildIndex(child, true);
        public virtual int GetChildIndex(Control child, bool throwException)
        {
            int i = IndexOf(child);
            if (i < 0 && throwException) throw new ArgumentException("Control is not a child", nameof(child));
            return i;
        }

        public virtual void SetChildIndex(Control child, int newIndex)
        {
            int i = IndexOf(child);
            if (i < 0) return;
            InnerList.RemoveAt(i);
            newIndex = Math.Clamp(newIndex < 0 ? InnerList.Count : newIndex, 0, InnerList.Count);
            InnerList.Insert(newIndex, child);
            Owner.OnChildrenChanged();
            Owner.PerformLayout(child, "ChildIndex");
        }

        public Control[] Find(string key, bool searchAllChildren)
        {
            List<Control> result = [];
            foreach (Control c in InnerList)
            {
                if (string.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase)) result.Add(c);
                if (searchAllChildren && c.HasChildren) result.AddRange(c.Controls.Find(key, true));
            }
            return [.. result];
        }

        public new IEnumerator GetEnumerator() => InnerList.ToArray().GetEnumerator();
        object ICloneable.Clone() => new ControlCollection(Owner);

        int IList.Add(object? value) { Add((Control?)value); return Count - 1; }
        void IList.Remove(object? value) => Remove(value as Control);
        bool IList.Contains(object? value) => Contains(value as Control);
        int IList.IndexOf(object? value) => IndexOf(value as Control);
        void IList.Insert(int index, object? value) => throw new NotSupportedException();
        void IList.RemoveAt(int index) => RemoveAt(index);
        void IList.Clear() => Clear();
        bool IList.IsFixedSize => false;
        bool IList.IsReadOnly => false;
        object? IList.this[int index] { get => this[index]; set => throw new NotSupportedException(); }
    }
}
