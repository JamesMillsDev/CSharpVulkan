using RaytracingVulkan;
using Silk.NET.Vulkan;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace Engine
{
    public unsafe partial class VkContext
    {
        public AllocatedImage CreateImage(uint width, uint height, Format imageFormat, MemoryPropertyFlags memoryFlags,
            ImageUsageFlags imageUsageFlags)
        {
            ImageCreateInfo imageInfo = new()
            {
                SType = StructureType.ImageCreateInfo,
                ImageType = ImageType.Type2D,
                Extent = new Extent3D(width, height, 1),
                Format = imageFormat,
                Samples = SampleCountFlags.Count1Bit,
                SharingMode = SharingMode.Exclusive,
                InitialLayout = ImageLayout.Undefined,
                Tiling = ImageTiling.Optimal,
                Usage = imageUsageFlags,
                MipLevels = 1,
                ArrayLayers = 1
            };
            Vk.CreateImage(device, ref imageInfo, null, out Image image);
            DeviceMemory deviceMemory = AllocateImage(image, memoryFlags);
            Vk.BindImageMemory(device, image, deviceMemory, 0);
            return new AllocatedImage { Image = image, Memory = deviceMemory };
        }

        public void DestroyImage(AllocatedImage allocatedImage)
        {
            Vk.FreeMemory(device, allocatedImage.Memory, null);
            Vk.DestroyImage(device, allocatedImage.Image, null);
        }

        public ImageView CreateImageView(Image image, Format imageFormat)
        {
            ImageViewCreateInfo createInfo = new()
            {
                SType = StructureType.ImageViewCreateInfo,
                Image = image,
                ViewType = ImageViewType.Type2D,
                Format = imageFormat,
                SubresourceRange =
                {
                    AspectMask = ImageAspectFlags.ColorBit,
                    BaseMipLevel = 0,
                    BaseArrayLayer = 0,
                    LevelCount = 1,
                    LayerCount = 1
                }
            };
            Vk.CreateImageView(device, ref createInfo, null, out ImageView imageView);
            return imageView;
        }

        public void DestroyImageView(ImageView imageView) => Vk.DestroyImageView(device, imageView, null);

        public AllocatedBuffer CreateBuffer(uint size, BufferUsageFlags usageFlags, MemoryPropertyFlags memoryFlags)
        {
            BufferCreateInfo bufferInfo = new()
            {
                SType = StructureType.BufferCreateInfo,
                Usage = usageFlags,
                Size = size,
                SharingMode = SharingMode.Exclusive
            };
            Vk.CreateBuffer(device, ref bufferInfo, null, out Buffer buffer);
            DeviceMemory deviceMemory = AllocateBuffer(buffer, memoryFlags);
            Vk.BindBufferMemory(device, buffer, deviceMemory, 0);
            return new AllocatedBuffer { buffer = buffer, memory = deviceMemory };
        }

        public void DestroyBuffer(AllocatedBuffer allocatedBuffer)
        {
            Vk.FreeMemory(device, allocatedBuffer.memory, null);
            Vk.DestroyBuffer(device, allocatedBuffer.buffer, null);
        }

        public Result MapMemory(DeviceMemory memory, ref void* pData) =>
            Vk.MapMemory(device, memory, 0, Vk.WholeSize, 0, ref pData);

        public void UnmapMemory(DeviceMemory memory) => Vk.UnmapMemory(device, memory);

        public void TransitionImageLayout(Image image, ImageLayout oldLayout, ImageLayout newLayout)
        {
            CommandBuffer cmd = BeginSingleTimeCommands();
            ImageSubresourceRange range = new(ImageAspectFlags.ColorBit, 0, 1, 0, 1);
            ImageMemoryBarrier barrierInfo = new()
            {
                SType = StructureType.ImageMemoryBarrier,
                OldLayout = oldLayout,
                NewLayout = newLayout,
                Image = image,
                SubresourceRange = range,
            };

            //determining AccessMasks and PipelineStageFlags from layouts
            PipelineStageFlags srcStage;
            PipelineStageFlags dstStage;
            if (oldLayout == ImageLayout.Undefined &&
                newLayout is ImageLayout.TransferDstOptimal or ImageLayout.TransferSrcOptimal)
            {
                barrierInfo.SrcAccessMask = 0;
                barrierInfo.DstAccessMask = AccessFlags.TransferWriteBit;
                srcStage = PipelineStageFlags.TopOfPipeBit;
                dstStage = PipelineStageFlags.TransferBit;
            }
            else if (oldLayout == ImageLayout.Undefined && newLayout is ImageLayout.General)
            {
                barrierInfo.SrcAccessMask = 0;
                barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
                srcStage = PipelineStageFlags.TopOfPipeBit;
                dstStage = PipelineStageFlags.ComputeShaderBit;
            }
            else if (oldLayout == ImageLayout.TransferDstOptimal && newLayout == ImageLayout.ShaderReadOnlyOptimal)
            {
                barrierInfo.SrcAccessMask = AccessFlags.TransferWriteBit;
                barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
                srcStage = PipelineStageFlags.TransferBit;
                dstStage = PipelineStageFlags.FragmentShaderBit;
            }
            else if (oldLayout == ImageLayout.TransferSrcOptimal && newLayout == ImageLayout.ShaderReadOnlyOptimal)
            {
                barrierInfo.SrcAccessMask = AccessFlags.TransferReadBit;
                barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
                srcStage = PipelineStageFlags.TransferBit;
                dstStage = PipelineStageFlags.FragmentShaderBit;
            }
            else if (oldLayout == ImageLayout.ShaderReadOnlyOptimal && newLayout == ImageLayout.TransferSrcOptimal)
            {
                barrierInfo.SrcAccessMask = AccessFlags.ShaderReadBit;
                barrierInfo.DstAccessMask = AccessFlags.TransferReadBit;
                srcStage = PipelineStageFlags.FragmentShaderBit;
                dstStage = PipelineStageFlags.TransferBit;
            }
            else if (oldLayout == ImageLayout.TransferDstOptimal && newLayout == ImageLayout.General)
            {
                barrierInfo.SrcAccessMask = AccessFlags.TransferWriteBit;
                barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
                srcStage = PipelineStageFlags.TransferBit;
                dstStage = PipelineStageFlags.ComputeShaderBit;
            }
            else if (oldLayout == ImageLayout.TransferSrcOptimal && newLayout == ImageLayout.General)
            {
                barrierInfo.SrcAccessMask = AccessFlags.TransferReadBit;
                barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
                srcStage = PipelineStageFlags.TransferBit;
                dstStage = PipelineStageFlags.ComputeShaderBit;
            }
            else if (oldLayout == ImageLayout.General && newLayout == ImageLayout.TransferSrcOptimal)
            {
                barrierInfo.SrcAccessMask = AccessFlags.ShaderReadBit;
                barrierInfo.DstAccessMask = AccessFlags.TransferReadBit;
                srcStage = PipelineStageFlags.ComputeShaderBit;
                dstStage = PipelineStageFlags.TransferBit;
            }
            else throw new Exception("Currently unsupported Layout Transition");

            Vk.CmdPipelineBarrier(cmd, srcStage, dstStage, 0, 0, null, 0, null, 1, ref barrierInfo);
            EndSingleTimeCommands(cmd);
        }

        public void CopyBufferToImage(Buffer buffer, Image image, Extent3D imageExtent)
        {
            CommandBuffer cmd = BeginSingleTimeCommands();
            ImageSubresourceLayers layers = new(ImageAspectFlags.ColorBit, 0, 0, 1);
            BufferImageCopy copyRegion = new(0, 0, 0, layers, null, imageExtent);
            Vk.CmdCopyBufferToImage(cmd, buffer, image, ImageLayout.TransferDstOptimal, 1, ref copyRegion);
            EndSingleTimeCommands(cmd);
        }

        public void CopyImageToBuffer(Image image, Buffer buffer, Extent3D imageExtent, ImageLayout layout)
        {
            CommandBuffer cmd = BeginSingleTimeCommands();
            ImageSubresourceLayers layers = new(ImageAspectFlags.ColorBit, 0, 0, 1);
            BufferImageCopy copyRegion = new(0, 0, 0, layers, null, imageExtent);
            Vk.CmdCopyImageToBuffer(cmd, image, layout, buffer, 1, ref copyRegion);
            EndSingleTimeCommands(cmd);
        }

        public CommandBuffer AllocateCommandBuffer()
        {
            CommandBufferAllocateInfo allocInfo = new CommandBufferAllocateInfo
            {
                SType = StructureType.CommandBufferAllocateInfo,
                CommandPool = commandPool,
                CommandBufferCount = 1,
                Level = CommandBufferLevel.Primary
            };
            Vk.AllocateCommandBuffers(device, ref allocInfo, out CommandBuffer commandBuffer);
            return commandBuffer;
        }

        public CommandBuffer BeginSingleTimeCommands()
        {
            CommandBufferAllocateInfo allocInfo = new()
            {
                SType = StructureType.CommandBufferAllocateInfo,
                CommandPool = commandPool,
                CommandBufferCount = 1,
                Level = CommandBufferLevel.Primary
            };
            Vk.AllocateCommandBuffers(device, ref allocInfo, out CommandBuffer commandBuffer);
            BeginCommandBuffer(commandBuffer);
            return commandBuffer;
        }

        public void BeginCommandBuffer(CommandBuffer cmd)
        {
            CommandBufferBeginInfo beginInfo = new()
            {
                SType = StructureType.CommandBufferBeginInfo,
                Flags = CommandBufferUsageFlags.None
            };
            Vk.BeginCommandBuffer(cmd, ref beginInfo);
        }

        public void EndCommandBuffer(CommandBuffer cmd)
        {
            Vk.EndCommandBuffer(cmd);
            SubmitInfo submitInfo = new SubmitInfo
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers = &cmd
            };
            SubmitMainQueue(submitInfo, default);
        }

        public void EndSingleTimeCommands(CommandBuffer cmd)
        {
            Vk.EndCommandBuffer(cmd);
            SubmitInfo submitInfo = new()
            {
                SType = StructureType.SubmitInfo,
                CommandBufferCount = 1,
                PCommandBuffers = &cmd
            };
            SubmitMainQueue(submitInfo, default);
            WaitForQueue();
            Vk.FreeCommandBuffers(device, commandPool, 1, ref cmd);
        }

        private uint FindMemoryTypeIndex(uint filter, MemoryPropertyFlags flags)
        {
            Vk.GetPhysicalDeviceMemoryProperties(physicalDevice, out PhysicalDeviceMemoryProperties props);
            for (int i = 0; i < props.MemoryTypeCount; i++)
            {
                if ((filter & (uint)(1 << i)) != 0u && (props.MemoryTypes[i].PropertyFlags & flags) == flags)
                    return (uint)i;
            }

            throw new Exception("Unable to find suitable memory type");
        }

        public DeviceMemory Allocate(MemoryRequirements memoryRequirements, MemoryPropertyFlags propertyFlags)
        {
            ulong size = memoryRequirements.Size;
            uint typeIndex = FindMemoryTypeIndex(memoryRequirements.MemoryTypeBits, propertyFlags);
            MemoryAllocateInfo allocInfo = new()
            {
                SType = StructureType.MemoryAllocateInfo,
                AllocationSize = size,
                MemoryTypeIndex = typeIndex
            };
            Vk.AllocateMemory(device, ref allocInfo, null, out DeviceMemory deviceMemory);
            return deviceMemory;
        }

        private DeviceMemory AllocateImage(Image image, MemoryPropertyFlags propertyFlags)
        {
            Vk.GetImageMemoryRequirements(device, image, out MemoryRequirements memReq);
            return Allocate(memReq, propertyFlags);
        }

        private DeviceMemory AllocateBuffer(Buffer buffer, MemoryPropertyFlags propertyFlags)
        {
            Vk.GetBufferMemoryRequirements(device, buffer, out MemoryRequirements memReq);
            return Allocate(memReq, propertyFlags);
        }
    }
}