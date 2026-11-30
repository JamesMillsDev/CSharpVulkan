using System.Runtime.InteropServices;
using Silk.NET.Vulkan;

namespace Engine
{
    public unsafe partial class VkContext
    {
        public DescriptorPool CreateDescriptorPool(DescriptorPoolSize[] poolSizes)
        {
            fixed (DescriptorPoolSize* pPoolSizes = poolSizes)
            {
                DescriptorPoolCreateInfo createInfo = new()
                {
                    SType = StructureType.DescriptorPoolCreateInfo,
                    PoolSizeCount = (uint) poolSizes.Length,
                    PPoolSizes = pPoolSizes,
                    MaxSets = 1,
                    Flags = DescriptorPoolCreateFlags.FreeDescriptorSetBit
                };
                vk.CreateDescriptorPool(device, ref createInfo, null, out DescriptorPool descriptorPool);
                return descriptorPool;
            }
        }
        public void DestroyDescriptorPool(DescriptorPool descriptorPool) =>
            vk.DestroyDescriptorPool(device, descriptorPool, null);
        public DescriptorSet AllocateDescriptorSet(DescriptorPool pool, DescriptorSetLayout setLayout)
        {
            DescriptorSetAllocateInfo allocInfo = new()
            {
                SType = StructureType.DescriptorSetAllocateInfo,
                DescriptorPool = pool,
                DescriptorSetCount = 1,
                PSetLayouts = &setLayout
            };
            vk.AllocateDescriptorSets(device, ref allocInfo, out DescriptorSet descriptorSet);
            return descriptorSet;
        }
        public void UpdateDescriptorSetImage(ref DescriptorSet set, DescriptorImageInfo imageInfo, DescriptorType type,
            uint binding)
        {
            WriteDescriptorSet write = new()
            {
                SType = StructureType.WriteDescriptorSet,
                DstSet = set,
                DstBinding = binding,
                DstArrayElement = 0,
                DescriptorCount = 1,
                PImageInfo = &imageInfo,
                DescriptorType = type
            };
            vk.UpdateDescriptorSets(device, 1, &write, 0, null);
        }
        public void BindComputeDescriptorSet(CommandBuffer cmd, DescriptorSet set, PipelineLayout layout) =>
            vk.CmdBindDescriptorSets(cmd, PipelineBindPoint.Compute, layout, 0, 1, ref set, 0, null);
        public void Dispatch(CommandBuffer cmd, uint groupCountX, uint groupCountY, uint groupCountZ) =>
            vk.CmdDispatch(cmd, groupCountX, groupCountY, groupCountZ);
        public DescriptorSetLayout CreateDescriptorSetLayout(DescriptorSetLayoutBinding[] bindings)
        {
            fixed (DescriptorSetLayoutBinding* pBindings = bindings)
            {
                DescriptorSetLayoutCreateInfo layoutCreateInfo = new()
                {
                    SType = StructureType.DescriptorSetLayoutCreateInfo,
                    BindingCount = (uint)bindings.Length,
                    PBindings = pBindings
                };
                vk.CreateDescriptorSetLayout(device, ref layoutCreateInfo, null, out DescriptorSetLayout setLayout);
                return setLayout;
            }
        }
        public void DestroyDescriptorSetLayout(DescriptorSetLayout setLayout) =>
            vk.DestroyDescriptorSetLayout(device, setLayout, null);
    
        public ShaderModule LoadShaderModule(string filename)
        {
            byte[] shaderCode = File.ReadAllBytes(filename);
            fixed (byte* pShaderCode = shaderCode)
            {
                ShaderModuleCreateInfo createInfo = new()
                {
                    SType = StructureType.ShaderModuleCreateInfo,
                    CodeSize = (nuint) shaderCode.Length,
                    PCode = (uint*)pShaderCode,
                };
                vk.CreateShaderModule(device, ref createInfo, null, out ShaderModule module);
                return module;
            }
        }
        public void DestroyShaderModule(ShaderModule shaderModule) => vk.DestroyShaderModule(device, shaderModule, null);
        public PipelineLayout CreatePipelineLayout(DescriptorSetLayout setLayout)
        {
            PipelineLayoutCreateInfo layoutInfo = new()
            {
                SType = StructureType.PipelineLayoutCreateInfo,
                SetLayoutCount = 1,
                PSetLayouts = &setLayout
            };
            vk.CreatePipelineLayout(device, ref layoutInfo, null, out PipelineLayout pipelineLayout);
            return pipelineLayout;
        }
        public void DestroyPipelineLayout(PipelineLayout layout) => vk.DestroyPipelineLayout(device, layout, null);

        public Pipeline CreateComputePipeline(PipelineLayout layout, ShaderModule shaderModule)
        {
            string entryPoint = "main";
            byte* pEntryPoint = (byte*)Marshal.StringToHGlobalAnsi(entryPoint);
            PipelineShaderStageCreateInfo stageInfo = new()
            {
                SType = StructureType.PipelineShaderStageCreateInfo,
                Stage = ShaderStageFlags.ComputeBit,
                Module = shaderModule,
                PName = pEntryPoint,
                Flags = PipelineShaderStageCreateFlags.None
            };
            ComputePipelineCreateInfo computeInfo = new()
            {
                SType = StructureType.ComputePipelineCreateInfo,
                Layout = layout,
                Stage = stageInfo
            };
            vk.CreateComputePipelines(device, default, 1, ref computeInfo, null, out Pipeline pipeline);
            return pipeline;
        }
        public void DestroyPipeline(Pipeline pipeline) => vk.DestroyPipeline(device, pipeline, null);
        public void BindComputePipeline(CommandBuffer cmd, Pipeline pipeline) => vk.CmdBindPipeline(cmd, PipelineBindPoint.Compute, pipeline);
    }
}