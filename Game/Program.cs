using Engine;
using RaytracingVulkan;
using Silk.NET.Vulkan;
using SkiaSharp;
using Buffer = System.Buffer;

unsafe
{
    using VkContext ctx = new();

    //pipeline creation
    DescriptorPoolSize[] poolSizes = [new() {Type = DescriptorType.StorageImage, DescriptorCount = 1000}];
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
    AllocatedImage image = ctx.CreateImage(500, 500, Format.R8G8B8A8Unorm, MemoryPropertyFlags.DeviceLocalBit, ImageUsageFlags.StorageBit | ImageUsageFlags.TransferDstBit | ImageUsageFlags.TransferSrcBit);
    ImageView imageView = ctx.CreateImageView(image.Image, Format.R8G8B8A8Unorm);
    ctx.TransitionImageLayout(image.Image, ImageLayout.Undefined, ImageLayout.General);
    DescriptorImageInfo imageInfo = new()
    {
        ImageLayout = ImageLayout.General,
        ImageView = imageView
    };
    ctx.UpdateDescriptorSetImage(ref descriptorSet, imageInfo, DescriptorType.StorageImage, 0);

    //execute compute shader
    CommandBuffer cmd = ctx.BeginSingleTimeCommands();
    ctx.BindComputePipeline(cmd, pipeline);
    ctx.BindComputeDescriptorSet(cmd, descriptorSet, pipelineLayout);
    ctx.Dispatch(cmd, 500/8, 500/8, 1);
    ctx.EndSingleTimeCommands(cmd);

    //destroy pipeline objects
    ctx.DestroyDescriptorPool(descriptorPool);
    ctx.DestroyDescriptorSetLayout(setLayout);
    ctx.DestroyShaderModule(shaderModule);
    ctx.DestroyPipelineLayout(pipelineLayout);
    ctx.DestroyPipeline(pipeline);

    void* mappedData = null;
    AllocatedBuffer buffer = ctx.CreateBuffer(500*500*4, BufferUsageFlags.TransferDstBit, MemoryPropertyFlags.HostVisibleBit);
    ctx.TransitionImageLayout(image.Image, ImageLayout.General, ImageLayout.TransferSrcOptimal);
    ctx.CopyImageToBuffer(image.Image, buffer.buffer, new Extent3D(500,500,1), ImageLayout.TransferSrcOptimal);
    ctx.TransitionImageLayout(image.Image, ImageLayout.TransferSrcOptimal, ImageLayout.General);

    //copy data using a staging buffer
    uint[] newImageData = new uint[500 * 500];
    ctx.MapMemory(buffer.memory, ref mappedData);
    fixed (void* pNewImageData = newImageData)
    {
        Buffer.MemoryCopy(mappedData, pNewImageData,
            newImageData.Length * sizeof(uint),
            newImageData.Length * sizeof(uint));
    }
    ctx.UnmapMemory(buffer.memory);
    ctx.DestroyBuffer(buffer);

    //save image
    SKImageInfo info = new(500, 500, SKColorType.Rgba8888, SKAlphaType.Premul);
    SKBitmap bmp = new();
    fixed (uint* pImageData = newImageData)
        bmp.InstallPixels(info, (nint) pImageData, info.RowBytes);
    using FileStream fs = File.Create("./render.png");
    bmp.Encode(fs, SKEncodedImageFormat.Png, 100);

    //destroy image objects
    ctx.DestroyImageView(imageView);
    ctx.DestroyImage(image);
}