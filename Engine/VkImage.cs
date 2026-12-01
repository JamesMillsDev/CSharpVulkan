using Silk.NET.Vulkan;
using SkiaSharp;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace Engine
{
    public sealed unsafe class VkImage : Allocation
    {
        public readonly uint width;
        public readonly uint height;
        public readonly Format format;
        public Extent3D ImageExtent => new(width, height, 1);

        public readonly Image image;
        private readonly ImageView imageView;
        private ImageLayout currentLayout;

        public VkImage(VkContext context, uint width, uint height, Format format, ImageUsageFlags imageUsageFlags) : base(context)
        {
            this.width = width;
            this.height = height;
            this.format = format;

            //create image
            ImageCreateInfo imageInfo = new()
            {
                SType = StructureType.ImageCreateInfo,
                ImageType = ImageType.Type2D,
                Extent = new Extent3D(this.width, this.height, 1),
                Format = this.format,
                Samples = SampleCountFlags.Count1Bit,
                SharingMode = SharingMode.Exclusive,
                InitialLayout = ImageLayout.Undefined,
                Tiling = ImageTiling.Linear,
                Usage = imageUsageFlags,
                MipLevels = 1,
                ArrayLayers = 1
            };
            Vk.CreateImage(Device, ref imageInfo, null, out image);
            currentLayout = ImageLayout.Undefined;

            //create and bind memory
            Vk.GetImageMemoryRequirements(Device, image, out MemoryRequirements memReq);
            memory = vkContext.Allocate(memReq, MemoryPropertyFlags.DeviceLocalBit);
            Vk.BindImageMemory(Device, image, memory, 0);

            //create view
            ImageViewCreateInfo viewInfo = new()
            {
                SType = StructureType.ImageViewCreateInfo,
                Image = image,
                ViewType = ImageViewType.Type2D,
                Format = this.format,
                SubresourceRange =
                {
                    AspectMask = ImageAspectFlags.ColorBit,
                    BaseMipLevel = 0,
                    BaseArrayLayer = 0,
                    LevelCount = 1,
                    LayerCount = 1
                }
            };
            Vk.CreateImageView(Device, ref viewInfo, null, out imageView);
        }

        public DescriptorImageInfo GetImageInfo() => new()
        {
            ImageLayout = ImageLayout.General,
            ImageView = imageView
        };

        public void TransitionLayoutImmediate(ImageLayout newLayout)
        {
            CommandBuffer cmd = vkContext.BeginSingleTimeCommands();
            TransitionLayout(cmd, newLayout);
            vkContext.EndSingleTimeCommands(cmd);
        }

        public void TransitionLayout(CommandBuffer cmd, ImageLayout newLayout)
        {
            ImageSubresourceRange range = new(ImageAspectFlags.ColorBit, 0, 1, 0, 1);
            ImageMemoryBarrier barrierInfo = new()
            {
                SType = StructureType.ImageMemoryBarrier,
                OldLayout = currentLayout,
                NewLayout = newLayout,
                Image = image,
                SubresourceRange = range,
            };

            //determining AccessMasks and PipelineStageFlags from layouts
            PipelineStageFlags srcStage;
            PipelineStageFlags dstStage;

            if (currentLayout == ImageLayout.Undefined)
            {
                barrierInfo.SrcAccessMask = 0;
                srcStage = PipelineStageFlags.TopOfPipeBit;
            }
            else if (currentLayout == ImageLayout.General)
            {
                barrierInfo.SrcAccessMask = AccessFlags.ShaderReadBit;
                srcStage = PipelineStageFlags.ComputeShaderBit;
            }
            else if (currentLayout == ImageLayout.TransferSrcOptimal)
            {
                barrierInfo.SrcAccessMask = AccessFlags.TransferReadBit;
                srcStage = PipelineStageFlags.TransferBit;
            }
            else if (currentLayout == ImageLayout.TransferDstOptimal)
            {
                barrierInfo.SrcAccessMask = AccessFlags.TransferWriteBit;
                srcStage = PipelineStageFlags.TransferBit;
            }
            else if (currentLayout == ImageLayout.ShaderReadOnlyOptimal)
            {
                barrierInfo.SrcAccessMask = AccessFlags.ShaderReadBit;
                srcStage = PipelineStageFlags.FragmentShaderBit;
            }
            else
            {
                throw new Exception($"Currently unsupported Layout Transition from {currentLayout} to {newLayout}");
            }

            if (newLayout == ImageLayout.TransferSrcOptimal)
            {
                barrierInfo.DstAccessMask = AccessFlags.TransferReadBit;
                dstStage = PipelineStageFlags.TransferBit;
            }
            else if (newLayout == ImageLayout.TransferDstOptimal)
            {
                barrierInfo.DstAccessMask = AccessFlags.TransferWriteBit;
                dstStage = PipelineStageFlags.TransferBit;
            }
            else if (newLayout == ImageLayout.ShaderReadOnlyOptimal)
            {
                barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
                dstStage = PipelineStageFlags.FragmentShaderBit;
            }
            else if (newLayout == ImageLayout.General)
            {
                barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
                dstStage = PipelineStageFlags.ComputeShaderBit;
            }
            else
            {
                throw new Exception($"Currently unsupported Layout Transition from {currentLayout} to {newLayout}");
            }

            Vk.CmdPipelineBarrier(cmd, srcStage, dstStage, 0, 0, null, 0, null, 1, ref barrierInfo);
            currentLayout = newLayout;
        }

        public void CopyToBufferImmediate(Buffer buffer)
        { 
            //check if usable as transfer source -> transition if not
            ImageLayout tmpLayout = currentLayout;
            if(currentLayout != ImageLayout.TransferSrcOptimal)
            {
                TransitionLayoutImmediate(ImageLayout.TransferSrcOptimal);
            }

            CommandBuffer cmd = vkContext.BeginSingleTimeCommands();
            ImageSubresourceLayers layers = new(ImageAspectFlags.ColorBit, 0, 0, 1);
            BufferImageCopy copyRegion = new(0, 0, 0, layers, null, ImageExtent);
            Vk.CmdCopyImageToBuffer(cmd, image, currentLayout, buffer, 1, ref copyRegion);
            vkContext.EndSingleTimeCommands(cmd);

            //transfer back to original layout if changed
            if(currentLayout != tmpLayout)
            {
                TransitionLayoutImmediate(ImageLayout.General);
            }
        }
        public void TransitionAndCopyToBuffer(CommandBuffer cmd, Buffer buffer)
        { 
            //check if usable as transfer source -> transition if not
            ImageLayout tmpLayout = currentLayout;
            if(currentLayout != ImageLayout.TransferSrcOptimal)
            {
                TransitionLayout(cmd, ImageLayout.TransferSrcOptimal);
            }

            CopyToBuffer(cmd, buffer);
            //transfer back to original layout if changed
            if(currentLayout != tmpLayout)
            {
                TransitionLayout(cmd, ImageLayout.General);
            }
        }

        public void CopyToBuffer(CommandBuffer cmd, Buffer buffer)
        {
            ImageSubresourceLayers layers = new(ImageAspectFlags.ColorBit, 0, 0, 1);
            BufferImageCopy copyRegion = new(0, 0, 0, layers, null, ImageExtent);
            Vk.CmdCopyImageToBuffer(cmd, image, currentLayout, buffer, 1, ref copyRegion);
        }

        public void SetData(void* source)
        {
            uint size = width * height * 4;
            using VkBuffer buffer = new(vkContext, size, BufferUsageFlags.TransferSrcBit,
                MemoryPropertyFlags.HostVisibleBit);

            //copy data using a staging buffer
            void* mappedData = null;
            buffer.Map(ref mappedData);
            System.Buffer.MemoryCopy(source, mappedData, size, size);
            buffer.Unmap();
            ImageLayout tmpLayout = currentLayout;
            if(currentLayout != ImageLayout.TransferDstOptimal)
            {
                TransitionLayoutImmediate(ImageLayout.TransferDstOptimal);
            }

            buffer.CopyToImage(this);

            if(currentLayout != tmpLayout)
            {
                TransitionLayoutImmediate(tmpLayout);
            }
        }

        public void CopyTo(void* destination)
        {
            //this is valid for R8G8B8A8 formats and permutations only
            uint size = width * height * 4;
            using VkBuffer buffer = new(vkContext, size, BufferUsageFlags.TransferDstBit,
                MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit | MemoryPropertyFlags.HostCachedBit);
            CopyToBufferImmediate(buffer.buffer);

            //copy data using a staging buffer
            void* mappedData = null;
            buffer.Map(ref mappedData);
            System.Buffer.MemoryCopy(mappedData, destination, size, size);
            buffer.Unmap();
        }

        public void Save(string destination)
        {
            uint[] imageData = new uint[width * height];
            fixed (void* pImageData = imageData)
            {
                CopyTo(pImageData);

                //color type is hardcoded! convert if needed
                SKImageInfo info = new((int) width, (int) height, SKColorType.Rgba8888, SKAlphaType.Premul);
                SKBitmap bmp = new();

                bmp.InstallPixels(info, (nint) pImageData, info.RowBytes);
                using FileStream fs = File.Create(destination);
                bmp.Encode(fs, SKEncodedImageFormat.Png, 100);
            }
        }

        public override void Dispose()
        {
            Vk.DestroyImageView(Device, imageView, null);
            Vk.FreeMemory(Device, memory, null);
            Vk.DestroyImage(Device, image, null);
        }
    }
}