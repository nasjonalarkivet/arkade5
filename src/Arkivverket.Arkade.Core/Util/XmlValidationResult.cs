using System.Collections.Generic;

namespace Arkivverket.Arkade.Core.Util
{
    public class XmlValidationResult
    {
        public IReadOnlyList<XmlValidationErrorGroup> ErrorGroups { get; }

        /// <summary>
        /// Errors found after the limit for the number of error groups was reached, that fit in none of the groups.
        /// </summary>
        public int NumberOfErrorsOfOtherKinds { get; }

        public XmlValidationResult(IReadOnlyList<XmlValidationErrorGroup> errorGroups, int numberOfErrorsOfOtherKinds)
        {
            ErrorGroups = errorGroups;
            NumberOfErrorsOfOtherKinds = numberOfErrorsOfOtherKinds;
        }
    }

    /// <summary>
    /// Errors whose messages are the same once the invalid value is removed.
    /// </summary>
    public class XmlValidationErrorGroup
    {
        public const int MaxNumberOfExampleValues = 3;

        public string MessageWithoutValue { get; }

        /// <summary>
        /// The message of the group's first error, with its value.
        /// </summary>
        public string FirstMessage { get; }

        public List<long> LineNumbers { get; } = new();

        /// <summary>
        /// The first distinct invalid values, at most <see cref="MaxNumberOfExampleValues"/>. Fewer than that means
        /// the group has no other values. Empty if the messages quote no value.
        /// </summary>
        public List<string> ExampleValues { get; } = new();

        public int NumberOfErrors => LineNumbers.Count;

        public XmlValidationErrorGroup(string messageWithoutValue, string firstMessage)
        {
            MessageWithoutValue = messageWithoutValue;
            FirstMessage = firstMessage;
        }

        internal void Add(long lineNumber, string value)
        {
            LineNumbers.Add(lineNumber);

            if (value != null && ExampleValues.Count < MaxNumberOfExampleValues && !ExampleValues.Contains(value))
                ExampleValues.Add(value);
        }
    }
}
