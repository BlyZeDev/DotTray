namespace DotTray.Items;

using System;

/// <summary>
/// The base of native menu items with a text
/// </summary>
public abstract class MenuItemBase : ItemBase
{
    internal event Action? Updated;

    /// <summary>
    /// The text of the item
    /// </summary>
    /// <remarks>
    /// An <c>&amp;</c> marks the next character as the access key, use <see cref="EscapeMnemonics(string)"/> to show a plain <c>&amp;</c>
    /// </remarks>
    public string Text
    {
        get;
        set
        {
            if (StringComparer.Ordinal.Equals(field, value)) return;

            field = value;
            Update();
        }
    }

    /// <summary>
    /// Whether the item is disabled
    /// </summary>
    public bool IsDisabled
    {
        get;
        set
        {
            if (field.Equals(value)) return;

            field = value;
            Update();
        }
    }

    internal MenuItemBase()
    {
        Text = "";
        IsDisabled = false;
    }

    internal abstract void RaiseClick();

    /// <summary>
    /// Updates an open menu with the changes of this item
    /// </summary>
    protected void Update() => Updated?.Invoke();

    /// <summary>
    /// Doubles every <c>&amp;</c> in <paramref name="text"/>, so it is shown instead of marking an access key
    /// </summary>
    /// <param name="text">The text to escape</param>
    /// <returns>The escaped text</returns>
    public static string EscapeMnemonics(string text) => text.Replace("&", "&&", StringComparison.Ordinal);
}

/// <summary>
/// The base of native menu items that can be clicked
/// </summary>
public abstract class MenuItemBase<T> : MenuItemBase where T : MenuItemBase<T>
{
    /// <summary>
    /// Called when the item is clicked
    /// </summary>
    public Action<T>? Clicked { get; set; }

    internal MenuItemBase() : base() { }

    internal override void RaiseClick() => Clicked?.Invoke((T)this);
}