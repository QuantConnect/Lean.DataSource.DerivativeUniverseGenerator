/*
 * QUANTCONNECT.COM - Democratizing Finance, Empowering Individuals.
 * Lean Algorithmic Trading Engine v2.0. Copyright 2014 QuantConnect Corporation.
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 *
 * You may obtain a copy of the License at http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
*/

using NUnit.Framework;
using NUnit.Framework.Legacy;
using QuantConnect.Data;
using QuantConnect.Data.Market;
using QuantConnect.DataSource.FuturesUniverseGenerator;
using QuantConnect.Lean.Engine.DataFeeds;
using QuantConnect.Securities;
using QuantConnect.Securities.Future;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace QuantConnect.DataSource.DerivativeUniverseGeneratorTests
{
    [TestFixture]
    public class FuturesUniverseGeneratorTests
    {
        private static readonly DateTime ProcessingDate = new DateTime(2026, 11, 19);
        private static readonly Symbol Canonical = Symbol.Create(Futures.Energy.CrudeOilWTI, SecurityType.Future, Market.NYMEX);

        private string _dataFolder;

        [SetUp]
        public void SetUp()
        {
            _dataFolder = Path.Combine(Path.GetTempPath(), $"futures-universe-generator-tests-{Guid.NewGuid():N}");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dataFolder))
            {
                Directory.Delete(_dataFolder, true);
            }
        }

        [Test]
        public void ChainIncludesQuoteAndOpenInterestContracts()
        {
            // 202702 only has quotes and 202907 only carries open interest; 202701 is in every file
            WriteMinuteZip(TickType.Quote, "202701", "202702");
            // the trade file is only read when there is no quote file, so 202703 (trades, no quotes, no open interest) is left out as before
            WriteMinuteZip(TickType.Trade, "202701", "202703");
            WriteMinuteZip(TickType.OpenInterest, "202701", "202907");

            var chain = GetChain();

            CollectionAssert.AreEqual(new[] { "202701", "202702", "202907" }, chain.Select(GetContractMonth).ToList());
        }

        [Test]
        public void ChainIncludesTradeAndOpenInterestContractsWhenThereIsNoQuoteFile()
        {
            // 202703 only has trades and 202907 only carries open interest; 202701 is in both files
            WriteMinuteZip(TickType.Trade, "202701", "202703");
            WriteMinuteZip(TickType.OpenInterest, "202701", "202907");

            var chain = GetChain();

            CollectionAssert.AreEqual(new[] { "202701", "202703", "202907" }, chain.Select(GetContractMonth).ToList());
        }

        [Test]
        public void ChainIsUnchangedWithoutAnOpenInterestFile()
        {
            WriteMinuteZip(TickType.Quote, "202701", "202702");
            WriteMinuteZip(TickType.Trade, "202701", "202703");

            var chain = GetChain();

            CollectionAssert.AreEqual(new[] { "202701", "202702" }, chain.Select(GetContractMonth).ToList());
        }

        [Test]
        public void ChainDoesNotListContractsTwiceNorExpiredContracts()
        {
            // 202611 expired in October 2026, before the processing date, so it is no longer part of the chain
            WriteMinuteZip(TickType.Quote, "202611", "202701", "202702");
            WriteMinuteZip(TickType.Trade, "202611", "202701", "202702");
            WriteMinuteZip(TickType.OpenInterest, "202611", "202701", "202702");

            var chain = GetChain();

            CollectionAssert.AreEqual(new[] { "202701", "202702" }, chain.Select(GetContractMonth).ToList());
        }

        [Test]
        public void OpenInterestOnlyContractIsWrittenWithZeroPricesAndVolume()
        {
            var contract = CreateContract("202907");
            var entry = new FutureUniverseEntry(contract);
            entry.Update(new Slice(ProcessingDate, new List<BaseData> { new OpenInterest(ProcessingDate, contract, 4746m) }, ProcessingDate));

            Assert.AreEqual("202907,0,0,0,0,0,4746", entry.ToCsv());
        }

        private List<Symbol> GetChain()
        {
            using var dataCacheProvider = new ZipDataCacheProvider(new DefaultDataProvider());
            var provider = new FutureChainSymbolProvider(dataCacheProvider, ProcessingDate, SecurityType.Future, Market.NYMEX, _dataFolder);
            var symbols = provider.GetSymbols();

            Assert.AreEqual(1, symbols.Count);
            Assert.IsTrue(symbols.TryGetValue(Canonical, out var chain));
            return chain;
        }

        private void WriteMinuteZip(TickType tickType, params string[] contractMonths)
        {
            var tickTypeLower = tickType.TickTypeToLower();
            var directory = Path.Combine(_dataFolder, "future", Market.NYMEX, "minute", Futures.Energy.CrudeOilWTI.ToLowerInvariant());
            Directory.CreateDirectory(directory);

            var dateStr = ProcessingDate.ToString("yyyyMMdd");
            using var zip = ZipFile.Open(Path.Combine(directory, $"{dateStr}_{tickTypeLower}.zip"), ZipArchiveMode.Create);
            foreach (var contractMonth in contractMonths)
            {
                var zipEntry = zip.CreateEntry($"{dateStr}_{Futures.Energy.CrudeOilWTI.ToLowerInvariant()}_minute_{tickTypeLower}_{contractMonth}.csv");
                using var writer = new StreamWriter(zipEntry.Open());
                writer.WriteLine("0,1");
            }
        }

        private static Symbol CreateContract(string contractMonth)
        {
            var expiry = FuturesExpiryUtilityFunctions.GetFutureExpirationFromContractMonth(Canonical,
                DateTime.ParseExact(contractMonth, DateFormat.YearMonth, null));
            return Symbol.CreateFuture(Futures.Energy.CrudeOilWTI, Market.NYMEX, expiry);
        }

        private static string GetContractMonth(Symbol symbol)
        {
            return FuturesExpiryUtilityFunctions.GetFutureContractMonth(symbol).ToString(DateFormat.YearMonth);
        }
    }
}
