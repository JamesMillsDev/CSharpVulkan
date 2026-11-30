using Silk.NET.Vulkan;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace Engine
{
    public struct AllocatedBuffer
    {
        public Buffer buffer;
        public DeviceMemory memory;
    }
}