using Silk.NET.Vulkan;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace Engine
{
    public sealed unsafe class VkBuffer : Allocation
    {
        public uint size;
        public Buffer buffer;

        private BufferUsageFlags bufferUsageFlags;
        private MemoryPropertyFlags memoryPropertyFlags;

        public VkBuffer(VkContext vkContext, uint size, BufferUsageFlags bufferUsageFlags,
            MemoryPropertyFlags memoryPropertyFlags) : base(vkContext)
        {
            this.size = size;
            this.bufferUsageFlags = bufferUsageFlags;
            this.memoryPropertyFlags = memoryPropertyFlags;

            // Create buffer
            BufferCreateInfo bufferInfo = new()
            {
                SType = StructureType.BufferCreateInfo,
                Usage = bufferUsageFlags,
                Size = size,
                SharingMode = SharingMode.Exclusive
            };

            if (Vk.CreateBuffer(Device, ref bufferInfo, null, out buffer) != Result.Success)
            {
                throw new InvalidOperationException("Failed to create buffer");
            }

            // Allocate and bind memory
            Vk.GetBufferMemoryRequirements(Device, buffer, out MemoryRequirements memoryRequirements);
            memory = vkContext.Allocate(memoryRequirements, memoryPropertyFlags);
            Vk.BindBufferMemory(Device, buffer, memory, 0);
        }

        public void CopyToImage(VkImage image)
        {
            CommandBuffer cmd = vkContext.BeginSingleTimeCommands();

            ImageSubresourceLayers layers = new(ImageAspectFlags.ColorBit, 0, 0, 1);
            BufferImageCopy copyRegion = new(0, 0, 0, layers, null, image.ImageExtent);
            Vk.CmdCopyBufferToImage(cmd, buffer, image.image, ImageLayout.TransferDstOptimal, 1, ref copyRegion);

            vkContext.EndSingleTimeCommands(cmd);
        }

        public override void Dispose()
        {
            Vk.FreeMemory(Device, memory, null);
            Vk.DestroyBuffer(Device, buffer, null);
        }
    }
}