using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public interface IPointerOverUi
    {
        // Test interactive UI at the original touch-down screen position in pixels.
        bool IsPointerOverUi(Vec2 touchDownScreenPixels);
    }
}
