using Silk.NET.Vulkan;

namespace Engine
{
	public unsafe class Texture : IDisposable
	{
		private readonly VkAllocatedImage img;
		private readonly ImageView imgView;

		public Texture(VkAllocatedImage image, Format imgFormat)
		{
			VkContext ctx = VkContext.Instance;

			if(ctx.VkInstance == null)
			{
				throw new InvalidOperationException("Instance is null");
			}

			if(ctx.Device == null)
			{
				throw new InvalidOperationException("Device is null");
			}

			img = image;

			ImageViewCreateInfo imgInfo = new()
			{
				SType = StructureType.ImageViewCreateInfo,
				Image = img,
				ViewType = ImageViewType.Type2D,
				Format = imgFormat,
				SubresourceRange =
				{
					AspectMask = ImageAspectFlags.ColorBit,
					BaseMipLevel = 0,
					BaseArrayLayer = 0,
					LayerCount = 1,
					LevelCount = 1,
				}
			};
			
			ctx.VkInstance.Api.CreateImageView(ctx.Device, ref imgInfo, null, out imgView);
		}

		public void Dispose()
		{
			VkContext ctx = VkContext.Instance;

			if(ctx.VkInstance == null)
			{
				throw new InvalidOperationException("Instance is null");
			}

			if(ctx.Device == null)
			{
				throw new InvalidOperationException("Device is null");
			}
			
			ctx.VkInstance.Api.DestroyImageView(ctx.Device, imgView, null);
		}

		public static implicit operator ImageView(Texture texture) => texture.imgView;
	}
}