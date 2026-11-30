using Silk.NET.Vulkan;

using System.Runtime.InteropServices;

namespace Engine
{
	public unsafe class VkPipeline : IDisposable
	{
		public readonly struct Shader : IDisposable
		{
			private readonly ShaderModule module;

			public Shader(string fileName)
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

				VkDevice device = ctx.Device;
				Vk vk = ctx.VkInstance.Api;

				byte[] shaderCode = File.ReadAllBytes(fileName);
				fixed(byte* shaderCodePtr = shaderCode)
				{
					ShaderModuleCreateInfo createInfo = new()
					{
						SType = StructureType.ShaderModuleCreateInfo,
						CodeSize = (nuint) shaderCode.Length,
						PCode = (uint*) shaderCodePtr
					};

					vk.CreateShaderModule(device, &createInfo, null, out module);
				}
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

				ctx.VkInstance?.Api.DestroyShaderModule(ctx.Device, module, null);
			}

			public static implicit operator ShaderModule(Shader shader) => shader.module;
		}

		public static VkPipeline CreateCompute(PipelineLayout layout, Shader shader)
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

			const string ENTRY_POINT = "main";
			byte* pEntryPoint = (byte*) Marshal.StringToHGlobalAnsi(ENTRY_POINT);

			PipelineShaderStageCreateInfo stageInfo = new()
			{
				SType = StructureType.PipelineShaderStageCreateInfo,
				Stage = ShaderStageFlags.ComputeBit,
				Module = shader,
				PName = pEntryPoint,
				Flags = PipelineShaderStageCreateFlags.None
			};

			ComputePipelineCreateInfo computeInfo = new()
			{
				SType = StructureType.ComputePipelineCreateInfo,
				Layout = layout,
				Stage = stageInfo
			};

			return ctx.VkInstance.Api.CreateComputePipelines(ctx.Device, default, 1, ref computeInfo, null,
			                                                 out Pipeline pipeline) != Result.Success
				       ? throw new InvalidOperationException("Failed to create pipeline")
				       : new VkPipeline(pipeline);
		}
		
		private readonly Pipeline pipeline;

		private VkPipeline(Pipeline pipeline)
		{
			this.pipeline = pipeline;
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
			
			ctx.VkInstance.Api.DestroyPipeline(ctx.Device, pipeline, null);
		}

		public static implicit operator Pipeline(VkPipeline pipeline) => pipeline.pipeline;
	}
}