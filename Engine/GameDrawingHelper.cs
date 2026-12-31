using System;
using Engine.Common;

namespace Engine
{
    using Format = Vortice.DXGI.Format;

    /// <summary>
    /// Drawing methods of buffer manager
    /// </summary>
    public static class GameDrawingHelper
    {
        /// <summary>
        /// Sets vertex buffers to device context
        /// </summary>
        /// <param name="dc">Device context</param>
        public static bool SetVertexBuffers(this Game game, IEngineDeviceContext dc)
        {
            if (dc == null)
            {
                return false;
            }

            var bufferManager = game.BufferManager;

            if (!bufferManager.Initilialized)
            {
                Game.Logger.WriteWarning(game, "Attempt to set vertex buffers to Input Assembler with no initialized manager");
                game.RaiseBufferWriteError("Vertex buffers", -1, BufferWriteErrorReason.ManagerNotInitialized, "Attempt to set vertex buffers to Input Assembler with no initialized manager");
                return false;
            }

            if (bufferManager.HasVertexBufferDescriptorsDirty())
            {
                Game.Logger.WriteWarning(game, "Attempt to set vertex buffers to Input Assembler with dirty descriptors");
                game.RaiseBufferWriteError("Vertex buffers", -1, BufferWriteErrorReason.BufferNotAllocated, "Attempt to set vertex buffers to Input Assembler with dirty descriptors");
                return false;
            }

            dc.IASetVertexBuffers(0, bufferManager.GetVertexBufferBindings());

            return true;
        }
        /// <summary>
        /// Sets input layout to device context
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="vertexShader">Vertex shader</param>
        /// <param name="descriptor">Buffer descriptor</param>
        /// <param name="topology">Topology</param>
        /// <param name="instanced">Use instancig data</param>
        public static bool SetInputAssembler(this Game game, IEngineDeviceContext dc, IEngineShader vertexShader, BufferDescriptor descriptor, Topology topology, bool instanced)
        {
            if (dc == null)
            {
                return false;
            }

            if (descriptor == null)
            {
                return true;
            }

            if (!descriptor.Ready)
            {
                game.RaiseBufferWriteError(descriptor.Id, descriptor.BufferDescriptionIndex, BufferWriteErrorReason.DescriptorNotReady, "Attempt to set technique to Input Assembler with a descriptor not ready for use");
                return false;
            }

            var bufferManager = game.BufferManager;

            if (!bufferManager.Initilialized)
            {
                Game.Logger.WriteWarning(game, "Attempt to set technique to Input Assembler with no initialized manager");
                game.RaiseBufferWriteError(descriptor.Id, descriptor.BufferDescriptionIndex, BufferWriteErrorReason.ManagerNotInitialized, "Attempt to set technique to Input Assembler with no initialized manager");
                return false;
            }

            var vertexBufferDescriptor = bufferManager.GetVertexBufferDescriptor(descriptor.BufferDescriptionIndex);
            if (vertexBufferDescriptor.Dirty)
            {
                Game.Logger.WriteWarning(game, $"Attempt to set technique in buffer description {descriptor.BufferDescriptionIndex} to Input Assembler with no allocated buffer");
                game.RaiseBufferWriteError(descriptor.Id, descriptor.BufferDescriptionIndex, BufferWriteErrorReason.BufferNotAllocated, $"Attempt to set technique in buffer description {descriptor.BufferDescriptionIndex} to Input Assembler with no allocated buffer");
                return false;
            }

            if (!bufferManager.GetOrCreateInputLayout(descriptor.Id, vertexShader, vertexBufferDescriptor, instanced, out var layout))
            {
                return false;
            }

            dc.IAInputLayout = layout;
            dc.IAPrimitiveTopology = topology;
            return true;
        }
        /// <summary>
        /// Sets index buffers to device context
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="descriptor">Buffer descriptor</param>
        public static bool SetIndexBuffer(this Game game, IEngineDeviceContext dc, BufferDescriptor descriptor)
        {
            if (dc == null)
            {
                return false;
            }

            if (descriptor == null)
            {
                dc.IASetIndexBuffer(null, Format.R32_UInt, 0);
                return true;
            }

            if (!descriptor.Ready)
            {
                game.RaiseBufferWriteError(descriptor.Id, descriptor.BufferDescriptionIndex, BufferWriteErrorReason.DescriptorNotReady, "Attempt to set index buffer to Input Assembler with a descriptor not ready for use");
                return false;
            }

            var bufferManager = game.BufferManager;

            if (!bufferManager.Initilialized)
            {
                Game.Logger.WriteWarning(game, "Attempt to set index buffers to Input Assembler with no initialized manager");
                game.RaiseBufferWriteError("Index buffers", -1, BufferWriteErrorReason.ManagerNotInitialized, "Attempt to set index buffers to Input Assembler with no initialized manager");
                return false;
            }

            var indexBufferDescriptor = bufferManager.GetIndexBufferDescriptor(descriptor.BufferDescriptionIndex);
            if (indexBufferDescriptor.Dirty)
            {
                Game.Logger.WriteWarning(game, $"Attempt to set index buffer in buffer description {descriptor.BufferDescriptionIndex} to Input Assembler with no allocated buffer");
                game.RaiseBufferWriteError(descriptor.Id, descriptor.BufferDescriptionIndex, BufferWriteErrorReason.BufferNotAllocated, $"Attempt to set index buffer in buffer description {descriptor.BufferDescriptionIndex} to Input Assembler with no allocated buffer");
                return false;
            }

            dc.IASetIndexBuffer(bufferManager.GetIndexBuffer(descriptor.BufferDescriptionIndex), Format.R32_UInt, 0);

            return true;
        }

        /// <summary>
        /// Writes instancing data
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="descriptor">Buffer descriptor</param>
        /// <param name="data">Instancig data</param>
        /// <param name="discard">Discards buffer content, no overwrite otherwise</param>
        public static bool WriteInstancingData<T>(this Game game, IEngineDeviceContext dc, BufferDescriptor descriptor, T[] data, bool discard = true)
            where T : unmanaged
        {
            var bufferManager = game.BufferManager;

            var descriptors = bufferManager.GetInstancingBufferDescriptors();
            var vertexBuffers = bufferManager.GetVertexBuffers();

            return game.WriteDiscardBuffer(dc, descriptor, data, descriptors, vertexBuffers, discard);
        }
        /// <summary>
        /// Writes instancing data
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="descriptor">Buffer descriptor</param>
        /// <param name="data">Instancing data</param>
        /// <param name="discard">Discards buffer content, no overwrite otherwise</param>
        public static bool WriteInstancingData<T>(this Game game, IEngineDeviceContext dc, BufferDescriptor descriptor, ReadOnlySpan<T> data, bool discard = true)
            where T : unmanaged
        {
            var bufferManager = game.BufferManager;

            var descriptors = bufferManager.GetInstancingBufferDescriptors();
            var vertexBuffers = bufferManager.GetVertexBuffers();

            return game.WriteDiscardBuffer(dc, descriptor, data, descriptors, vertexBuffers, discard);
        }
        /// <summary>
        /// Writes vertex data into buffer
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="dc">Device context</param>
        /// <param name="descriptor">Buffer descriptor</param>
        /// <param name="data">Data to write</param>
        /// <param name="discard">Discards buffer content, no overwrite otherwise</param>
        public static bool WriteVertexBuffer<T>(this Game game, IEngineDeviceContext dc, BufferDescriptor descriptor, T[] data, bool discard = true)
            where T : unmanaged
        {
            var bufferManager = game.BufferManager;

            var descriptors = bufferManager.GetVertexBufferDescriptors();
            var vertexBuffers = bufferManager.GetVertexBuffers();

            return game.WriteDiscardBuffer(dc, descriptor, data, descriptors, vertexBuffers, discard);
        }
        /// <summary>
        /// Writes vertex data into buffer
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="dc">Device context</param>
        /// <param name="descriptor">Buffer descriptor</param>
        /// <param name="data">Data to write</param>
        /// <param name="discard">Discards buffer content, no overwrite otherwise</param>
        public static bool WriteVertexBuffer<T>(this Game game, IEngineDeviceContext dc, BufferDescriptor descriptor, ReadOnlySpan<T> data, bool discard = true)
            where T : unmanaged
        {
            var bufferManager = game.BufferManager;

            var descriptors = bufferManager.GetVertexBufferDescriptors();
            var vertexBuffers = bufferManager.GetVertexBuffers();

            return game.WriteDiscardBuffer(dc, descriptor, data, descriptors, vertexBuffers, discard);
        }
        /// <summary>
        /// Writes index data into buffer
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="descriptor">Buffer descriptor</param>
        /// <param name="data">Data to write</param>
        /// <param name="discard">Discards buffer content, no overwrite otherwise</param>
        public static bool WriteIndexBuffer(this Game game, IEngineDeviceContext dc, BufferDescriptor descriptor, uint[] data, bool discard = true)
        {
            var bufferManager = game.BufferManager;

            var descriptors = bufferManager.GetIndexBufferDescriptors();
            var indexBuffers = bufferManager.GetIndexBuffers();

            return game.WriteDiscardBuffer(dc, descriptor, data, descriptors, indexBuffers, discard);
        }

        /// <summary>
        /// Writes data in buffer
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="dc">Device context</param>
        /// <param name="descriptor">Buffer descriptor</param>
        /// <param name="data">Data to write</param>
        /// <param name="bufferDescriptors">Buffer descriptors</param>
        /// <param name="buffers">Buffer list</param>
        /// <param name="discard">Discards buffer content, no overwrite otherwise</param>
        private static bool WriteDiscardBuffer<T>(this Game game, IEngineDeviceContext dc, BufferDescriptor descriptor, ReadOnlySpan<T> data, IEngineDescriptor[] bufferDescriptors, EngineBuffer[] buffers, bool discard)
            where T : unmanaged
        {
            if (!game.ValidateWriteBuffer(dc, descriptor, bufferDescriptors, buffers, out var buffer))
            {
                return false;
            }

            bool writed = discard
                ? dc.WriteDiscardBuffer(buffer, descriptor.BufferOffset, data)
                : WriteNoOverwrite(game, dc, buffer, descriptor, data);

            if (!writed)
            {
                game.RaiseBufferWriteError(descriptor.Id, descriptor.BufferDescriptionIndex, BufferWriteErrorReason.GpuWriteFailed, $"GPU write of {data.Length} elements failed at offset {descriptor.BufferOffset}");
                return false;
            }

            return true;
        }
        /// <summary>
        /// Writes data without overwriting, falling back to discard write on deferred contexts
        /// </summary>
        /// <typeparam name="T">Data type</typeparam>
        /// <param name="game">Game</param>
        /// <param name="dc">Device context</param>
        /// <param name="buffer">Buffer to write</param>
        /// <param name="descriptor">Buffer descriptor</param>
        /// <param name="data">Data to write</param>
        private static bool WriteNoOverwrite<T>(Game game, IEngineDeviceContext dc, EngineBuffer buffer, BufferDescriptor descriptor, ReadOnlySpan<T> data)
            where T : unmanaged
        {
            if (!dc.IsImmediateContext)
            {
                Game.Logger.WriteWarning(game, $"Invalid WriteNoOverwriteBuffer action into deferred dc: {dc}. WriteDiscardBuffer action performed instead.");

                return dc.WriteDiscardBuffer(buffer, descriptor.BufferOffset, data);
            }

            return dc.WriteNoOverwriteBuffer(buffer, descriptor.BufferOffset, data);
        }
        /// <summary>
        /// Validates write data parameters
        /// </summary>
        /// <param name="dc">Device context</param>
        /// <param name="descriptor">Buffer descriptor</param>
        /// <param name="bufferDescriptors">Buffer descriptors</param>
        /// <param name="buffers">Buffer list</param>
        /// <param name="buffer">Returns the buffer to update</param>
        private static bool ValidateWriteBuffer(this Game game, IEngineDeviceContext dc, BufferDescriptor descriptor, IEngineDescriptor[] bufferDescriptors, EngineBuffer[] buffers, out EngineBuffer buffer)
        {
            buffer = null;

            if (dc == null)
            {
                game.RaiseBufferWriteError(descriptor?.Id, descriptor?.BufferDescriptionIndex ?? -1, BufferWriteErrorReason.NoDeviceContext, "No device context available to write buffer data");
                return false;
            }

            if (descriptor?.Ready != true)
            {
                game.RaiseBufferWriteError(descriptor?.Id, descriptor?.BufferDescriptionIndex ?? -1, BufferWriteErrorReason.DescriptorNotReady, "Buffer descriptor is not ready (no valid buffer description index)");
                return false;
            }

            var bufferManager = game.BufferManager;

            if (!bufferManager.Initilialized)
            {
                game.RaiseBufferWriteError(descriptor.Id, descriptor.BufferDescriptionIndex, BufferWriteErrorReason.ManagerNotInitialized, $"Attempt to write data in buffer description {descriptor.BufferDescriptionIndex} with no initialized manager");
                return false;
            }

            var bufferDescriptor = bufferDescriptors[descriptor.BufferDescriptionIndex];
            if (bufferDescriptor.Dirty)
            {
                game.RaiseBufferWriteError(descriptor.Id, descriptor.BufferDescriptionIndex, BufferWriteErrorReason.BufferNotAllocated, $"Attempt to write data in buffer description {descriptor.BufferDescriptionIndex} with no allocated buffer");
                return false;
            }

            buffer = buffers[bufferDescriptor.BufferIndex];

            return true;
        }
    }
}
