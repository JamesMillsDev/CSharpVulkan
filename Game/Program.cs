using Engine;

using Silk.NET.Vulkan;

using SkiaSharp;

using Buffer = System.Buffer;

namespace Game
{
	public static class Program
	{
		public static unsafe void Main(string[] args)
		{
			using(VkContext ctx = VkContext.Create())
			{
				VkAllocatedBuffer buffer = ctx.CreateBuffer(500 * 500 * 4, BufferUsageFlags.TransferDstBit,
				                                            MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit);
				
				DescriptorPoolSize[] poolSizes = [new() { Type = DescriptorType.StorageImage, DescriptorCount = 1000 }];
				using VkDescriptorPool descriptorPool = new(poolSizes);

				DescriptorSetLayoutBinding binding = new()
				{
					Binding = 0,
					DescriptorCount = 1,
					DescriptorType = DescriptorType.StorageImage,
					StageFlags = ShaderStageFlags.ComputeBit
				};
				DescriptorSetLayout layout = ctx.CreateDescriptorSetLayout([binding]);
				DescriptorSet descriptorSet = descriptorPool.AllocateDescriptorSet(layout);

				using VkPipeline.Shader shader = new("./Resources/Shaders/raytracing.comp.spv");
				PipelineLayout pipelineLayout = ctx.CreatePipelineLayout(layout);
				using VkPipeline pipeline = VkPipeline.CreateCompute(pipelineLayout, shader);

				using VkAllocatedImage img = ctx.CreateImage(500, 500, Format.R8G8B8A8Unorm,
				                                               MemoryPropertyFlags.DeviceLocalBit,
				                                               ImageUsageFlags.StorageBit |
				                                               ImageUsageFlags.TransferDstBit |
				                                               ImageUsageFlags.TransferSrcBit);
				using Texture texture = new Texture(img, Format.R8G8B8A8Unorm);
				img.Transition(ImageLayout.Undefined, ImageLayout.General);

				DescriptorImageInfo imageInfo = new()
				{
					ImageLayout = ImageLayout.General,
					ImageView = texture
				};
				ctx.UpdateDescriptorSetImage(ref descriptorSet, imageInfo, DescriptorType.StorageImage, 0);

				ctx.CommandPool?.ImmediateSubmit(cmd =>
				{
					Vk vk = ctx.VkInstance.Api;
					vk.CmdBindPipeline(cmd, PipelineBindPoint.Compute, pipeline);
					vk.CmdBindDescriptorSets(cmd, PipelineBindPoint.Compute, pipelineLayout, 0, 1, descriptorSet, 0,
					                         null);
					vk.CmdDispatch(cmd, (500 + 31) / 32, (500 + 31) / 32, 1);
				});
				
				img.CopyTo(buffer, new Extent3D(500, 500, 1), ImageLayout.General);
				
				void* mapped = default;
				/*buffer.Map(ref mapped);
				fixed(void* imgData = texture)
				{
					Buffer.MemoryCopy(imgData, mapped, imageData.Length * sizeof(uint), imageData.Length * sizeof(uint));
				}

				buffer.Unmap();
				img.Transition(ImageLayout.Undefined, ImageLayout.TransferDstOptimal);
				img.CopyBuffer(buffer, new Extent3D(500, 500, 1));
				img.Transition(ImageLayout.TransferDstOptimal, ImageLayout.General);

				buffer.Dispose();
				buffer = ctx.CreateBuffer(500 * 500 * 4, BufferUsageFlags.TransferDstBit, MemoryPropertyFlags.HostVisibleBit);

				img.CopyTo(buffer, new Extent3D(500, 500, 1), ImageLayout.General);*/
				
				uint[] newImageData = new uint[500 * 500];
				buffer.Map(ref mapped);
				fixed(void* newImgData = newImageData)
				{
					Buffer.MemoryCopy(mapped, newImgData,
					                  newImageData.Length * sizeof(uint),
					                  newImageData.Length * sizeof(uint));
				}
				buffer.Unmap();
				
				SKImageInfo info = new SKImageInfo(500, 500, SKColorType.Rgba8888, SKAlphaType.Premul);
				SKBitmap bmp = new();
				fixed(uint* imgData = newImageData)
				{
					bmp.InstallPixels(info, (nint) imgData, info.RowBytes);
				}

				using FileStream fs = File.Create("./render.png");
				bmp.Encode(fs, SKEncodedImageFormat.Png, 100);
				
				buffer.Dispose();

				/*VkAllocatedImage img = ctx.CreateImage(500, 500, Format.R8G8B8A8Unorm, MemoryPropertyFlags.DeviceLocalBit, ImageUsageFlags.StorageBit | ImageUsageFlags.TransferDstBit | ImageUsageFlags.TransferSrcBit);
				VkAllocatedBuffer buffer = ctx.CreateBuffer(500 * 500 * 4, BufferUsageFlags.TransferSrcBit, MemoryPropertyFlags.HostVisibleBit);

				uint[] imageData = new uint[500 * 500];
				for (int i = 0; i < 500; i++)
				{
					for (int j = 0; j < 500; j++)
					{
						float x = i / 500f;
						float y = j / 500f;
						imageData[i + j * 500] = 0xff000000 | (uint) (x * 255f) << 8 | (uint) (y * 255f);
					}
				}

				void* mapped = default;
				buffer.Map(ref mapped);
				fixed(void* imgData = imageData)
				{
					Buffer.MemoryCopy(imgData, mapped, imageData.Length * sizeof(uint), imageData.Length * sizeof(uint));
				}

				buffer.Unmap();
				img.Transition(ImageLayout.Undefined, ImageLayout.TransferDstOptimal);
				img.CopyBuffer(buffer, new Extent3D(500, 500, 1));
				img.Transition(ImageLayout.TransferDstOptimal, ImageLayout.General);

				buffer.Dispose();
				buffer = ctx.CreateBuffer(500 * 500 * 4, BufferUsageFlags.TransferDstBit, MemoryPropertyFlags.HostVisibleBit);

				img.CopyTo(buffer, new Extent3D(500, 500, 1), ImageLayout.General);

				uint[] newImageData = new uint[500 * 500];
				buffer.Map(ref mapped);
				fixed(void* newImgData = newImageData)
				{
					Buffer.MemoryCopy(mapped, newImgData,
					                  newImageData.Length * sizeof(uint),
					                  newImageData.Length * sizeof(uint));
				}
				buffer.Unmap();

				SKImageInfo info = new SKImageInfo(500, 500, SKColorType.Rgba8888, SKAlphaType.Premul);
				SKBitmap bmp = new();
				fixed(uint* imgData = newImageData)
				{
					bmp.InstallPixels(info, (nint) imgData, info.RowBytes);
				}

				using FileStream fs = File.Create("./render.png");
				bmp.Encode(fs, SKEncodedImageFormat.Png, 100);

				buffer.Dispose();
				img.Dispose();*/
			}
		}
	}
}