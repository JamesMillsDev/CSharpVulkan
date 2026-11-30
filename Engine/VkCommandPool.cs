using Silk.NET.Vulkan;

namespace Engine
{
	public unsafe class VkCommandPool : IDisposable
	{
		private readonly CommandPool commandPool;

		private readonly Vk api;
		private readonly Device device;

		public VkCommandPool(VkInstance instance, VkDevice device, VkQueue queue)
		{
			api = instance.Api;
			this.device = device;
			
			CommandPoolCreateInfo commandPoolCreateInfo = new()
			{
				SType = StructureType.CommandPoolCreateInfo,
				QueueFamilyIndex = queue.index,
				Flags = CommandPoolCreateFlags.TransientBit | CommandPoolCreateFlags.ResetCommandBufferBit
			};

			if(api.CreateCommandPool(this.device, &commandPoolCreateInfo, null, out commandPool) != Result.Success)
			{
				throw new Exception("Could not create command pool");
			}
		}

		public void Dispose()
		{
			api.DestroyCommandPool(device, commandPool, null);
		}

		public void ImmediateSubmit(Action<CommandBuffer> action)
		{
			VkQueue? mainQueue = VkContext.Instance.MainQueue;
			if(mainQueue == null)
			{
				throw new InvalidOperationException("Main Queue must be valid!");
			}
			
			CommandBufferAllocateInfo allocateInfo = new()
			{
				SType = StructureType.CommandBufferAllocateInfo,
				CommandPool = commandPool,
				CommandBufferCount = 1,
				Level = CommandBufferLevel.Primary
			};
			
			api.AllocateCommandBuffers(device, ref allocateInfo, out CommandBuffer commandBuffer);
			CommandBufferBeginInfo beginInfo = new()
			{
				SType = StructureType.CommandBufferBeginInfo,
				Flags = CommandBufferUsageFlags.None
			};
			
			api.BeginCommandBuffer(commandBuffer, ref beginInfo);
			action(commandBuffer);
			api.EndCommandBuffer(commandBuffer);

			SubmitInfo submitInfo = new()
			{
				SType = StructureType.SubmitInfo,
				CommandBufferCount = 1,
				PCommandBuffers = &commandBuffer
			};
			
			Submit(submitInfo, default, mainQueue);
			Wait(mainQueue);
			
			api.FreeCommandBuffers(device, commandPool, 1, ref commandBuffer);
		}

		public Result Submit(SubmitInfo submitInfo, Fence fence, VkQueue queue)
		{
			return api.QueueSubmit(queue.queue, 1, &submitInfo, fence);
		}

		public Result Wait(VkQueue queue) => api.QueueWaitIdle(queue);
	}
}