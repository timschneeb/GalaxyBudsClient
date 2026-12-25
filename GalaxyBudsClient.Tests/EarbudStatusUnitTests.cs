using System.Buffers.Binary;
using FluentAssertions;
using GalaxyBudsClient.Interface.ViewModels.Controls;
using GalaxyBudsClient.Message;
using GalaxyBudsClient.Message.Decoder;
using GalaxyBudsClient.Model.Constants;

namespace GalaxyBudsClient.Tests;

[TestFixture]
public class EarbudStatusUnitTests
{
    [Test]
    public void PartialResponse_KeepsTheValuesOfTheMissingSide()
    {
        var viewModel = new EarbudStatusUnitViewModel();
        viewModel.UpdateMeasurements(Response(305, 322));
        var (left, right) = (viewModel.LeftTemperature, viewModel.RightTemperature);

        // Buds4 Pro first send the values of the main earbud only
        viewModel.UpdateMeasurements(Response(310, 0));

        viewModel.LeftTemperature.Should().BeGreaterThan(left);
        viewModel.RightTemperature.Should().Be(right);

        viewModel.UpdateMeasurements(Response(310, 330));
        viewModel.RightTemperature.Should().BeGreaterThan(right);
    }

    [Test]
    public void EmptyResponse_IsIgnored()
    {
        var viewModel = new EarbudStatusUnitViewModel();
        viewModel.UpdateMeasurements(Response(305, 322));
        var (left, right) = (viewModel.LeftTemperature, viewModel.RightTemperature);

        viewModel.UpdateMeasurements(Response(0, 0));

        viewModel.LeftTemperature.Should().Be(left);
        viewModel.RightTemperature.Should().Be(right);
    }

    private static DebugGetAllDataDecoder Response(short left, short right)
    {
        var payload = new byte[125];
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(55), left);
        BinaryPrimitives.WriteInt16LittleEndian(payload.AsSpan(57), right);
        return new DebugGetAllDataDecoder(new SppMessage(MsgIds.DEBUG_GET_ALL_DATA, MsgTypes.Response, payload, Models.Buds4Pro));
    }
}
