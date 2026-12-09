/*
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *   http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace DotPulsar.Exceptions;

/// <summary>
/// Exception thrown when trying to send a message that exceeds the max message size
/// </summary>
public sealed class TooLargeMessageException : DotPulsarException
{
    /// <summary>
    /// Initializes a new instance using the specified message size and maximum message size.
    /// </summary>
    public TooLargeMessageException(int messageSize, int maxMessageSize)
        : base($"The message size is {messageSize} bytes but the maximum message size allowed is {maxMessageSize} bytes")
    {
        MessageSize = messageSize;
        MaxMessageSize = maxMessageSize;
    }

    /// <summary>
    /// The size of the message that exceeded the maximum message size.
    /// </summary>
    public int MessageSize { get; }

    /// <summary>
    /// The maximum message size allowed.
    /// </summary>
    public int MaxMessageSize { get; }
}
