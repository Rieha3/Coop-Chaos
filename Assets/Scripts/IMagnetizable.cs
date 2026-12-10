using UnityEngine;

public interface IMagnetizable
{
    /// <summary>Called by the Magnet every physics step while it is on and this object is in range.</summary>
    public void PullToMagnet(Magnet magnet);

    /// <summary>Called by the Magnet when it turns off. Drop the object if this magnet is holding it.</summary>
    public void ReleaseFromMagnet(Magnet magnet);
}
