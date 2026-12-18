using System.Text;

namespace Bison.Tests.Unit;

public class PhotoServiceValidationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task UploadPhotoAsync_Too_Short_Rejects_Stream(int length) // This method tests that a header that's too short is rejected as expected
    {
        // Arrange
        var imageDirectory = Path.Combine(Path.GetTempPath(), $"BisonTests-{Guid.NewGuid()}"); // Create a temporary path for the test images, as it won't be actually used

        IPhotoService service = new PhotoService(imageDirectory); // Create the service with the "fake" directory

        byte[] photoBytes = new byte[length]; // Create the byte array that represents the photo

        if (length >= 3) // Emulate part of the JPEG header
        {
            photoBytes[0] = 0xFF;
            photoBytes[1] = 0xD8;
            photoBytes[2] = 0xFF;
        }

        using var testStream = new MemoryStream(photoBytes); // Create the stream from the byte array

        // Act and assert that the method throws as intended
        await Assert.ThrowsAsync<ArgumentException>(() => service.UploadPhotoAsync(testStream));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UploadPhotoAsync_Incomplete_WebP_Header_Rejects_Stream(bool hasRiff) // This method tests that an incorrectly constructed WebP header is rejected as expected
    {
        // Arrange
        var imageDirectory = Path.Combine(Path.GetTempPath(), $"BisonTests-{Guid.NewGuid()}"); // Create a temporary path for the test images, as it won't be actually used

        IPhotoService service = new PhotoService(imageDirectory); // Create the service with the "fake" directory

        byte[] photoBytes = new byte[12]; // Create the byte array that represents the WebP photo

        if (hasRiff) // In one case, the header will only have the RIFF bytes, in the other, the header will only have the WebP bytes
        {
            Encoding.ASCII.GetBytes("RIFF").CopyTo(photoBytes, 0);
        }
        else
        {
            Encoding.ASCII.GetBytes("WEBP").CopyTo(photoBytes, 8);
        }

        using var testStream = new MemoryStream(photoBytes); // Create the stream from the byte array

        // Act and assert that the method throws as intended
        await Assert.ThrowsAsync<ArgumentException>(() => service.UploadPhotoAsync(testStream));
    }
}