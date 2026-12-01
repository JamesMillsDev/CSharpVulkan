using Engine;
using Silk.NET.Vulkan;

using VkContext ctx = new();
DescriptorPoolSize[] poolSizes = [new() { Type = DescriptorType.StorageImage, DescriptorCount = 1000 }];
DescriptorPool descriptorPool = ctx.CreateDescriptorPool(poolSizes);
DescriptorSetLayoutBinding binding = new()
{
    Binding = 0,
    DescriptorCount = 1,
    DescriptorType = DescriptorType.StorageImage,
    StageFlags = ShaderStageFlags.ComputeBit
};
DescriptorSetLayout setLayout = ctx.CreateDescriptorSetLayout([binding]);
DescriptorSet descriptorSet = ctx.AllocateDescriptorSet(descriptorPool, setLayout);

ShaderModule shaderModule = ctx.LoadShaderModule("./Resources/Shaders/raytracing.comp.spv");
PipelineLayout pipelineLayout = ctx.CreatePipelineLayout(setLayout);
Pipeline pipeline = ctx.CreateComputePipeline(pipelineLayout, shaderModule);

//image creation
VkImage image = new(ctx, 500, 500, Format.R8G8B8A8Unorm,
    ImageUsageFlags.StorageBit | ImageUsageFlags.TransferDstBit | ImageUsageFlags.TransferSrcBit);
image.TransitionLayoutImmediate(ImageLayout.General);
DescriptorImageInfo imageInfo = image.GetImageInfo();
ctx.UpdateDescriptorSetImage(ref descriptorSet, imageInfo, DescriptorType.StorageImage, 0);

//execute compute shader
CommandBuffer cmd = ctx.BeginSingleTimeCommands();
ctx.BindComputePipeline(cmd, pipeline);
ctx.BindComputeDescriptorSet(cmd, descriptorSet, pipelineLayout);
ctx.Dispatch(cmd, 500 / 8, 500 / 8, 1);
ctx.EndSingleTimeCommands(cmd);

//destroy pipeline objects
ctx.DestroyDescriptorPool(descriptorPool);
ctx.DestroyDescriptorSetLayout(setLayout);
ctx.DestroyShaderModule(shaderModule);
ctx.DestroyPipelineLayout(pipelineLayout);
ctx.DestroyPipeline(pipeline);

//save image
image.Save("./render.png");

//destroy image objects
image.Dispose();