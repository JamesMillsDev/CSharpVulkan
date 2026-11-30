using Silk.NET.Vulkan;

using Buffer = Silk.NET.Vulkan.Buffer;

namespace Engine
{
	public abstract unsafe class VkBuffer(VkInstance instance, VkDevice device) : IDisposable
	{
		public Buffer buffer;
		protected DeviceMemory memory;

		protected readonly VkInstance instance = instance;
		protected readonly VkDevice device = device;

		public abstract void Dispose();

		public Result Map(ref void* data)
		{
			Vk api = instance.Api;

			return api.MapMemory(device, memory, 0, Vk.WholeSize, 0, ref data);
		}

		public void Unmap()
		{
			Vk api = instance.Api;
			api.UnmapMemory(device, memory);
		}
	}

	public unsafe class VkAllocatedBuffer : VkBuffer
	{

		public VkAllocatedBuffer(uint size, BufferUsageFlags usageFlags, MemoryPropertyFlags memoryFlags, VkInstance vk, VkDevice device)
			: base(vk, device)
		{
			BufferCreateInfo bufferInfo = new BufferCreateInfo
			{
				SType = StructureType.BufferCreateInfo,
				Usage = usageFlags,
				Size = size,
				SharingMode = SharingMode.Exclusive
			};

			Vk api = instance.Api;
			api.CreateBuffer(device, &bufferInfo, null, out buffer);
			memory = Allocate(memoryFlags);
			api.BindBufferMemory(device, buffer, memory, 0);
		}

		public override void Dispose()
		{
			Vk api = instance.Api;
			api.FreeMemory(device, memory, null);
			api.DestroyBuffer(device, buffer, null);
		}

		private DeviceMemory Allocate(MemoryPropertyFlags memoryFlags)
		{
			instance.Api.GetBufferMemoryRequirements(device, buffer, out MemoryRequirements memoryRequirements);

			return instance.Allocate(memoryRequirements, memoryFlags, device);
		}
	}

	public unsafe class VkAllocatedImage : VkBuffer
	{
		public Image image;

		public VkAllocatedImage(uint width, uint height, Format imageFormat, MemoryPropertyFlags memoryFlags, ImageUsageFlags imageUsageFlags, VkInstance vk, VkDevice device)
			: base(vk, device)
		{
			ImageCreateInfo imageInfo = new ImageCreateInfo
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

			Vk api = instance.Api;
			api.CreateImage(device, &imageInfo, null, out image);
			memory = Allocate(memoryFlags);
			api.BindImageMemory(device, image, memory, 0);
		}

		public override void Dispose()
		{
			Vk api = instance.Api;
			api.FreeMemory(device, memory, null);
			api.DestroyImage(device, image, null);
		}

		public void Transition(ImageLayout oldLayout, ImageLayout newLayout)
		{
			VkContext.Instance.CommandPool?.ImmediateSubmit(cmdBuffer =>
			{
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

				if(oldLayout == ImageLayout.Undefined && newLayout is ImageLayout.TransferDstOptimal or ImageLayout.TransferSrcOptimal)
				{
					barrierInfo.SrcAccessMask = 0;
					barrierInfo.DstAccessMask = AccessFlags.TransferWriteBit;
					srcStage = PipelineStageFlags.TopOfPipeBit;
					dstStage = PipelineStageFlags.TransferBit;
				}
				else if(oldLayout == ImageLayout.Undefined && newLayout is ImageLayout.General)
				{
					barrierInfo.SrcAccessMask = 0;
					barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
					srcStage = PipelineStageFlags.TopOfPipeBit;
					dstStage = PipelineStageFlags.ComputeShaderBit;
				}
				else if(oldLayout == ImageLayout.TransferDstOptimal && newLayout == ImageLayout.ShaderReadOnlyOptimal)
				{
					barrierInfo.SrcAccessMask = AccessFlags.TransferWriteBit;
					barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
					srcStage = PipelineStageFlags.TransferBit;
					dstStage = PipelineStageFlags.FragmentShaderBit;
				}
				else if(oldLayout == ImageLayout.TransferSrcOptimal && newLayout == ImageLayout.ShaderReadOnlyOptimal)
				{
					barrierInfo.SrcAccessMask = AccessFlags.TransferReadBit;
					barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
					srcStage = PipelineStageFlags.TransferBit;
					dstStage = PipelineStageFlags.FragmentShaderBit;
				}
				else if(oldLayout == ImageLayout.ShaderReadOnlyOptimal && newLayout == ImageLayout.TransferSrcOptimal)
				{
					barrierInfo.SrcAccessMask = AccessFlags.ShaderReadBit;
					barrierInfo.DstAccessMask = AccessFlags.TransferReadBit;
					srcStage = PipelineStageFlags.FragmentShaderBit;
					dstStage = PipelineStageFlags.TransferBit;
				}
				else if(oldLayout == ImageLayout.TransferDstOptimal && newLayout == ImageLayout.General)
				{
					barrierInfo.SrcAccessMask = AccessFlags.TransferWriteBit;
					barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
					srcStage = PipelineStageFlags.TransferBit;
					dstStage = PipelineStageFlags.ComputeShaderBit;
				}
				else if(oldLayout == ImageLayout.TransferSrcOptimal && newLayout == ImageLayout.General)
				{
					barrierInfo.SrcAccessMask = AccessFlags.TransferReadBit;
					barrierInfo.DstAccessMask = AccessFlags.ShaderReadBit;
					srcStage = PipelineStageFlags.TransferBit;
					dstStage = PipelineStageFlags.ComputeShaderBit;
				}
				else if(oldLayout == ImageLayout.General && newLayout == ImageLayout.TransferSrcOptimal)
				{
					barrierInfo.SrcAccessMask = AccessFlags.ShaderReadBit;
					barrierInfo.DstAccessMask = AccessFlags.TransferReadBit;
					srcStage = PipelineStageFlags.ComputeShaderBit;
					dstStage = PipelineStageFlags.TransferBit;
				}
				else
				{
					throw new Exception("Currently unsupported Layout Transition");
				}
				
				instance.Api.CmdPipelineBarrier(cmdBuffer, srcStage, dstStage, 0, 0, null, 0, null, 1, ref barrierInfo);
			});
		}

		public void CopyBuffer(VkAllocatedBuffer buffer, Extent3D imageExtent)
		{
			VkContext.Instance.CommandPool?.ImmediateSubmit(cmdBuffer =>
			{
				ImageSubresourceLayers layers = new(ImageAspectFlags.ColorBit, 0, 0, 1);
				BufferImageCopy copyRegion = new(0, 0, 0, layers, default, imageExtent);
				
				instance.Api.CmdCopyBufferToImage(cmdBuffer, buffer.buffer, image, ImageLayout.TransferDstOptimal, 1, ref copyRegion);
			});
		}

		public void CopyTo(VkAllocatedBuffer buffer, Extent3D imageExtent, ImageLayout layout)
		{
			VkContext.Instance.CommandPool?.ImmediateSubmit(cmdBuffer =>
			{
				ImageSubresourceLayers layers = new ImageSubresourceLayers(ImageAspectFlags.ColorBit, 0, 0, 1);
				BufferImageCopy copyRegion = new BufferImageCopy(0, 0, 0, layers, default, imageExtent);
				
				instance.Api.CmdCopyImageToBuffer(cmdBuffer, image, layout, buffer.buffer, 1, ref copyRegion);
			});
		}

		private DeviceMemory Allocate(MemoryPropertyFlags memoryFlags)
		{
			instance.Api.GetImageMemoryRequirements(device, image, out MemoryRequirements memoryRequirements);

			return instance.Allocate(memoryRequirements, memoryFlags, device);
		}

		public static implicit operator Image(VkAllocatedImage img) => img.image;
	}
}