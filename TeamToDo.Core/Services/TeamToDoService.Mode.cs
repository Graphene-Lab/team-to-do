using TeamToDo.Core.Domain;

namespace TeamToDo.Core.Services;

public sealed partial class TeamToDoService
{
    /// <summary>Mode of this device: boss or employee.</summary>
    public UserMode Mode => State.Settings?.Mode ?? UserMode.Boss;

    /// <summary>True when a PIN protects the return to boss mode.</summary>
    public bool HasPin => !string.IsNullOrEmpty(State.Settings?.PinHash);

    /// <summary>Sets the PIN that unlocks the boss mode.</summary>
    public void SetPin(string pin)
    {
        if (string.IsNullOrWhiteSpace(pin) || pin.Trim().Length < 4)
            throw new DomainException(DomainError.PinRequired);
        var (salt, hash) = PinLock.Create(pin.Trim());
        State.Settings.PinSalt = salt;
        State.Settings.PinHash = hash;
        Persist();
    }

    /// <summary>Switches to employee mode; the PIN is mandatory to be able to get back out.</summary>
    public void SetMode(UserMode mode)
    {
        if (mode == UserMode.Employee && !HasPin)
            throw new DomainException(DomainError.PinRequired);
        State.Settings.Mode = mode;
        Persist();
    }

    /// <summary>Returns to boss mode, checking the PIN.</summary>
    public void ExitEmployeeMode(string pin)
    {
        if (!HasPin)
            throw new DomainException(DomainError.PinRequired);
        if (!PinLock.Verify(pin, State.Settings.PinSalt, State.Settings.PinHash))
            throw new DomainException(DomainError.WrongPin);
        State.Settings.Mode = UserMode.Boss;
        Persist();
    }
}
