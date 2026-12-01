using Silk.NET.Vulkan;

namespace Engine
{
    public abstract unsafe class Allocation : IDisposable
    {
        protected Vk Vk => vkContext.Vk;
        protected Device Device => vkContext.Device;

        protected readonly VkContext vkContext;

        protected DeviceMemory memory;

        protected Allocation(VkContext vkContext) => this.vkContext = vkContext;

        public Result Map(ref void* pData) => Vk.MapMemory(Device, memory, 0, Vk.WholeSize, 0, ref pData);
        public void Unmap() => Vk.UnmapMemory(Device, memory);

        public abstract void Dispose();
    }
}