using AgentCommunication.Desktop.Features.Login.QrCodes;
using AgentCommunication.Desktop.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Login.QrCodes;

public sealed class QrMatrixBuilderTests
{
    [Fact(DisplayName = "Код квадратний, без полів: кутова мітка починається з першої клітинки")]
    public void Build_CutsQuietZone()
    {
        const int finderSize = 7;
        QrMatrixBuilder builder = new();

        QrMatrix matrix = builder.Build(Samples.QrLoginUrl);

        int expectedCount = matrix.Size * matrix.Size;
        Assert.Equal(expectedCount, matrix.DarkCells.Count);
        Assert.All(matrix.DarkCells.Take(finderSize), Assert.True);
        Assert.False(matrix.DarkCells[finderSize]);
    }
}
