/*
 * QUANTCONNECT.COM - Democratizing Finance, Empowering Individuals.
 * Lean Algorithmic Trading Engine v2.0. Copyright 2014 QuantConnect Corporation.
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
*/

using QuantConnect.Data;
using QuantConnect.Data.Market;
using QuantConnect.Data.UniverseSelection;
using QuantConnect.DataSource.DerivativeUniverseGenerator;

namespace QuantConnect.DataSource.FuturesUniverseGenerator
{
    /// <summary>
    /// Representation of a future contract universe entry
    /// </summary>
    public class FutureUniverseEntry : BaseContractUniverseFileEntry
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FutureUniverseEntry"/> class.
        /// </summary>
        /// <param name="symbol"></param>
        public FutureUniverseEntry(Symbol symbol)
           : base(symbol)
        {
        }

        /// <summary>
        /// Update the entry with the data from the slice.
        /// </summary>
        public override void Update(Slice slice)
        {
            base.Update(slice);

            if (slice.TryGet<OpenInterest>(Symbol, out var openInterest))
            {
                OpenInterest = openInterest.Value;
            }
        }

        /// <summary>
        /// Returns a CSV representation of the future contract's data.
        /// </summary>
        public override string ToCsv()
        {
            // Use Lean's FutureUniverse class to generate the CSV to avoid writing/reading mistakes.
            // A contract without open interest data on the processing date is written with zero open interest
            return FutureUniverse.ToCsv(Symbol, Open, High, Low, Close, Volume, OpenInterest ?? 0m);
        }

        /// <summary>
        /// Gets the header of the CSV file
        /// </summary>
        public override string GetHeader()
        {
            return FutureUniverse.CsvHeader;
        }
    }
}