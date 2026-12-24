using FluentAssertions;
using GalaxyBudsClient.Interface.ViewModels.Pages;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests;

[TestFixture]
public class RenameTests
{
    private static SppAlternativeMessage Decode(string hex) =>
        new(SppMessage.Decode(Convert.FromHexString(hex), Models.Buds4Pro, true));

    [Test]
    // Sent by Buds4 Pro without any request while the rename page is open
    [TestCase("FC065001428001C00ECC")]
    [TestCase("FC081001451F020101A6F5CC")]
    public void OtherMessages_DoNotConfirmRename(string hex)
    {
        RenamePageViewModel.IsRenameConfirmation(Decode(hex)).Should().BeFalse();
    }

    [Test]
    public void NameAcknowledgement_ConfirmsRename()
    {
        var message = new SppAlternativeMessage(MsgIds.UNIVERSAL_MSG_ID_ACKNOWLEDGEMENT,
            [0xC4, 0x07, 0x03, 0x08, 0, 0, 0, 0, 0, 0, 0, 0, 0x08, 0x03, 0x04, .. "Buds"u8], MsgTypes.Response);

        RenamePageViewModel.IsRenameConfirmation(message).Should().BeTrue();
    }

    [Test]
    public void EmptyAcknowledgement_DoesNotConfirmRename()
    {
        var message = new SppAlternativeMessage(MsgIds.UNIVERSAL_MSG_ID_ACKNOWLEDGEMENT, [], MsgTypes.Response);

        RenamePageViewModel.IsRenameConfirmation(message).Should().BeFalse();
    }
}
