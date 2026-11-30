using Silk.NET.Vulkan;

namespace Engine
{
	public unsafe class VkDescriptorPool : IDisposable
	{
		private readonly DescriptorPool pool;

		public VkDescriptorPool(DescriptorPoolSize[] poolSizes)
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

			fixed(DescriptorPoolSize* ptr = poolSizes)
			{
				DescriptorPoolCreateInfo createInfo = new()
				{
					SType = StructureType.DescriptorPoolCreateInfo,
					PoolSizeCount = (uint) poolSizes.Length,
					PPoolSizes = ptr,
					MaxSets = 1,
					Flags = DescriptorPoolCreateFlags.None,
				};

				ctx.VkInstance.Api.CreateDescriptorPool(ctx.Device, ref createInfo, null, out pool);
			}
		}

		public DescriptorSet AllocateDescriptorSet(DescriptorSetLayout setLayout)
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

			DescriptorSetAllocateInfo allocateInfo = new()
			{
				SType = StructureType.DescriptorSetAllocateInfo,
				DescriptorPool = pool,
				DescriptorSetCount = 1,
				PSetLayouts = &setLayout,
			};

			return ctx.VkInstance.Api.AllocateDescriptorSets(ctx.Device, ref allocateInfo, out DescriptorSet set) !=
			       Result.Success
				       ? throw new InvalidOperationException("DescriptorSet allocation failed")
				       : set;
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

			ctx.VkInstance.Api.DestroyDescriptorPool(ctx.Device, pool, null);
		}
	}
}