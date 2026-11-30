using System.Runtime.InteropServices;

using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.EXT;

namespace Engine
{
	public class VkContext : IDisposable
	{
		public static VkContext Instance { get; private set; }

		private static List<string> EnabledInstanceExtensions
		{
			get
			{
				List<string> enabledInstanceExtensions = [ExtDebugUtils.ExtensionName];
				if(RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
				{
					enabledInstanceExtensions.Add("VK_LAYER_portability_enumeration");
				}

				return enabledInstanceExtensions;
			}
		}

		private static List<string> EnabledLayers => ["VK_LAYER_KHRONOS_validation"];

		public static VkContext Create()
		{
			Instance = new VkContext();

			return Instance;
		}

		public VkInstance? VkInstance { get; }
		public VkDevice? Device { get; }
		public VkCommandPool? CommandPool { get; }
		public VkQueue? MainQueue { get; }

		private readonly Stack<IDisposable> disposables = new();

		private VkContext()
		{
			Instance = this;

			try
			{
				VkArrayStrings arrayStrings = new(EnabledLayers, EnabledInstanceExtensions);

				VkInstance = QueueDestruction(new VkInstance(ref arrayStrings));

				uint mainQueueIndex = 0u;
				Device = QueueDestruction(new VkDevice(ref arrayStrings, VkInstance, ref mainQueueIndex));

				VkInstance.Api.GetDeviceQueue(Device, mainQueueIndex, 0, out Queue mainVkQueue);
				MainQueue = QueueDestruction(new VkQueue(mainQueueIndex, mainVkQueue));

				CommandPool = QueueDestruction(new VkCommandPool(VkInstance, Device, MainQueue));

				arrayStrings.Dispose();
			}
			catch(Exception e)
			{
				Console.WriteLine(e);
			}
		}

		public VkAllocatedImage CreateImage(uint width, uint height, Format imageFormat,
		                                    MemoryPropertyFlags memoryFlags, ImageUsageFlags imageUsageFlags)
		{
			if(VkInstance == null)
			{
				throw new InvalidOperationException("Instance is null");
			}

			return Device == null
				       ? throw new InvalidOperationException("Device is null")
				       : new VkAllocatedImage(width, height, imageFormat, memoryFlags, imageUsageFlags, VkInstance,
				                              Device);
		}

		public VkAllocatedBuffer CreateBuffer(uint size, BufferUsageFlags usageFlags, MemoryPropertyFlags memoryFlags)
		{
			if(VkInstance == null)
			{
				throw new InvalidOperationException("Instance is null");
			}

			return Device == null
				       ? throw new InvalidOperationException("Device is null")
				       : new VkAllocatedBuffer(size, usageFlags, memoryFlags, VkInstance, Device);
		}

		public unsafe DescriptorSetLayout CreateDescriptorSetLayout(DescriptorSetLayoutBinding[] bindings)
		{
			if(VkInstance == null)
			{
				throw new InvalidOperationException("Instance is null");
			}

			if(Device == null)
			{
				throw new InvalidOperationException("Device is null");
			}

			fixed(DescriptorSetLayoutBinding* pBindings = bindings)
			{
				DescriptorSetLayoutCreateInfo createInfo = new()
				{
					SType = StructureType.DescriptorSetLayoutCreateInfo,
					BindingCount = 1,
					PBindings = pBindings
				};

				return VkInstance.Api.CreateDescriptorSetLayout(Device, ref createInfo, null,
				                                                out DescriptorSetLayout layout) != Result.Success
					       ? throw new InvalidOperationException("Failed to create descriptor set layout")
					       : layout;
			}
		}

		public unsafe void DestroyDescriptorSetLayout(DescriptorSetLayout layout)
		{
			if(VkInstance == null)
			{
				throw new InvalidOperationException("Instance is null");
			}

			if(Device == null)
			{
				throw new InvalidOperationException("Device is null");
			}

			VkInstance.Api.DestroyDescriptorSetLayout(Device, layout, null);
		}

		public unsafe PipelineLayout CreatePipelineLayout(DescriptorSetLayout layout)
		{
			if(VkInstance == null)
			{
				throw new InvalidOperationException("Instance is null");
			}

			if(Device == null)
			{
				throw new InvalidOperationException("Device is null");
			}

			PipelineLayoutCreateInfo createInfo = new()
			{
				SType = StructureType.PipelineLayoutCreateInfo,
				SetLayoutCount = 1,
				PSetLayouts = &layout
			};

			return
				VkInstance.Api.CreatePipelineLayout(Device, ref createInfo, null, out PipelineLayout pipelineLayout) !=
				Result.Success
					? throw new InvalidOperationException("Failed to create pipeline layout")
					: pipelineLayout;
		}

		public unsafe void DestroyPipelineLayout(PipelineLayout layout)
		{
			if(VkInstance == null)
			{
				throw new InvalidOperationException("Instance is null");
			}

			if(Device == null)
			{
				throw new InvalidOperationException("Device is null");
			}

			VkInstance.Api.DestroyPipelineLayout(Device, layout, null);
		}

		public void Dispose()
		{
			while(disposables.Count > 0)
			{
				disposables.Pop().Dispose();
			}
		}

		private T QueueDestruction<T>(T resource) where T : IDisposable
		{
			disposables.Push(resource);

			return resource;
		}

		public unsafe void UpdateDescriptorSetImage(ref DescriptorSet set, DescriptorImageInfo imageInfo, DescriptorType type,
		                                     uint binding)
		{
			if(VkInstance == null)
			{
				throw new InvalidOperationException("Instance is null");
			}

			if(Device == null)
			{
				throw new InvalidOperationException("Device is null");
			}

			WriteDescriptorSet write = new WriteDescriptorSet
			{
				SType = StructureType.WriteDescriptorSet,
				DstSet = set,
				DstBinding = binding,
				DstArrayElement = 0,
				DescriptorCount = 1,
				PImageInfo = &imageInfo,
				DescriptorType = type
			};
			
			VkInstance.Api.UpdateDescriptorSets(Device, 1, ref write, 0, default);
		}
	}
}