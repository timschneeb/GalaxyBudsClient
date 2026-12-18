using System.IO;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Message.Parameter;

public class LockTouchpadAckParameter : MessageAsDictionary, IAckParameter
{
    public bool TouchpadLock { get; }
    
    public bool TapOn { get; }
    public bool DoubleTapOn { get; }
    public bool TripleTapOn { get; }
    public bool TouchAndHoldOn { get; }
    public bool ForCallDoubleTap { get; }
    public bool ForCallTouchAndHold { get; }
    public bool SwipeOn { get; }
    
    public bool SupportsAdvancedTouchLock { get; }

    public LockTouchpadAckParameter(BinaryReader reader, Models? model = null)
    {
        TargetModel = model ?? TargetModel;

        if (TargetModel is Models.Buds4 or Models.Buds4Pro)
        {
            // R540/R640 echo the gesture flags and force the hold flag on.
            try
            {
                reader.ReadBoolean(); // master switch, not exposed
                TapOn = reader.ReadBoolean();
                DoubleTapOn = reader.ReadBoolean();
                TripleTapOn = reader.ReadBoolean();
                TouchAndHoldOn = reader.ReadBoolean();
                ForCallDoubleTap = reader.ReadBoolean();
                ForCallTouchAndHold = reader.ReadBoolean();
                SwipeOn = reader.ReadBoolean();
                SupportsAdvancedTouchLock = true;
            }
            catch (EndOfStreamException)
            {
                // Partial payload; keep what was read
            }

            return;
        }

        var master = reader.ReadBoolean();
        TouchpadLock = TargetModel != Models.BudsOn && master;
        
        try {
            TapOn = reader.ReadBoolean();
            DoubleTapOn = reader.ReadBoolean();
            TripleTapOn = reader.ReadBoolean();
            TouchAndHoldOn = reader.ReadBoolean();
            ForCallDoubleTap = reader.ReadBoolean();
            ForCallTouchAndHold = reader.ReadBoolean();
            SupportsAdvancedTouchLock = true;
        }
        catch (EndOfStreamException) {
            SupportsAdvancedTouchLock = false;
        }
    }
}
