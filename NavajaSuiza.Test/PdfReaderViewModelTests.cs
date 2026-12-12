using Microsoft.Extensions.Logging;
using Moq;
using NavajaSuiza.Core.Models;
using NavajaSuiza.Core.ViewModels;

namespace NavajaSuiza.Test;

public class PdfReaderViewModelTests
{
    private readonly Mock<ILogger<PdfReaderViewModel>> _loggerMock = new();

    private PdfReaderViewModel CreateSut(DocumentSession session) => new(_loggerMock.Object, session);

    [Fact]
    public void Attach_WhenSessionReady_ExposesStreamAndFileName()
    {
        var session = new DocumentSession();
        using var stream = new MemoryStream([0x25, 0x50, 0x44, 0x46]);
        session.Complete(stream, "test.pdf");

        var sut = CreateSut(session);
        sut.Attach();

        Assert.True(sut.IsFileLoaded);
        Assert.False(sut.IsLoading);
        Assert.Equal("test.pdf", sut.FileName);
        Assert.Same(stream, sut.PdfDocumentStream);
    }

    [Fact]
    public void Attach_WhenSessionLoading_IsLoadingWithoutFile()
    {
        var session = new DocumentSession();
        session.BeginLoading("test.pdf");

        var sut = CreateSut(session);
        sut.Attach();

        Assert.True(sut.IsLoading);
        Assert.False(sut.IsFileLoaded);
        Assert.Equal("test.pdf", sut.FileName);
    }

    [Fact]
    public void SessionFailed_RaisesOpenFailed()
    {
        var session = new DocumentSession();
        session.BeginLoading("test.pdf");

        var sut = CreateSut(session);
        var failed = false;
        sut.OpenFailed += () => failed = true;
        sut.Attach();

        session.Fail("test.pdf");

        Assert.True(failed);
        Assert.False(sut.IsFileLoaded);
        Assert.False(sut.IsLoading);
    }

    [Fact]
    public void Detach_StopsReactingToSession()
    {
        var session = new DocumentSession();
        var sut = CreateSut(session);
        sut.Attach();
        sut.Detach();

        using var stream = new MemoryStream([1, 2, 3]);
        session.Complete(stream, "test.pdf");

        Assert.Null(sut.PdfDocumentStream);
        Assert.False(sut.IsFileLoaded);
    }
}
