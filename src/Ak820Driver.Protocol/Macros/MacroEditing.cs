namespace Ak820Driver.Protocol.Macros;

/// <summary>Edits a macro's steps by hand. Every edit returns new steps and leaves the old ones alone.</summary>
public static class MacroEditing
{
    /// <summary>Adds a press and its release after a step.</summary>
    /// <param name="steps">The macro.</param>
    /// <param name="afterPosition">Step to insert after; null adds at the end.</param>
    /// <param name="input">The key or mouse button.</param>
    /// <param name="delayMilliseconds">Wait after the press and after the release.</param>
    /// <returns>The new steps.</returns>
    public static IReadOnlyList<MacroAction> InsertTap(IReadOnlyList<MacroAction> steps, int? afterPosition, MacroInput input, int delayMilliseconds) =>
        Insert(steps, afterPosition, input.Press(delayMilliseconds), input.Release(delayMilliseconds));

    /// <summary>Adds steps after a step.</summary>
    /// <param name="steps">The macro.</param>
    /// <param name="afterPosition">Step to insert after; null adds at the end.</param>
    /// <param name="added">The steps to add.</param>
    /// <returns>The new steps.</returns>
    public static IReadOnlyList<MacroAction> Insert(IReadOnlyList<MacroAction> steps, int? afterPosition, params MacroAction[] added)
    {
        ArgumentNullException.ThrowIfNull(steps);
        var position = afterPosition is { } after ? after + 1 : steps.Count;
        return [.. steps.Take(position), .. added, .. steps.Skip(position)];
    }

    /// <summary>Moves a step up or down.</summary>
    /// <param name="steps">The macro.</param>
    /// <param name="position">The step to move.</param>
    /// <param name="offset">-1 for up, 1 for down.</param>
    /// <returns>The new steps, unchanged when the step would leave the macro.</returns>
    public static IReadOnlyList<MacroAction> Move(IReadOnlyList<MacroAction> steps, int position, int offset)
    {
        ArgumentNullException.ThrowIfNull(steps);
        var target = position + offset;
        if (position < 0 || position >= steps.Count || target < 0 || target >= steps.Count)
        {
            return steps;
        }

        var moved = steps.ToList();
        moved.RemoveAt(position);
        moved.Insert(target, steps[position]);
        return moved;
    }

    /// <summary>
    /// Inputs still held when the macro ends. The keyboard would leave them pressed, so such a macro must not
    /// be written.
    /// </summary>
    /// <param name="steps">The macro.</param>
    /// <returns>Each held input once, in the order they were pressed.</returns>
    public static IReadOnlyList<MacroInput> HeldAtEnd(IReadOnlyList<MacroAction> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        var held = new List<MacroInput>();
        foreach (var step in steps)
        {
            var input = new MacroInput(step.Kind, step.Code);
            held.Remove(input);
            if (step.IsPress)
            {
                held.Add(input);
            }
        }

        return held;
    }

    /// <summary>Adds the missing releases at the end, last pressed first.</summary>
    /// <param name="steps">The macro.</param>
    /// <returns>Steps that leave nothing held.</returns>
    public static IReadOnlyList<MacroAction> ReleaseHeld(IReadOnlyList<MacroAction> steps) =>
        [.. steps, .. HeldAtEnd(steps).Reverse().Select(input => input.Release(0))];
}
