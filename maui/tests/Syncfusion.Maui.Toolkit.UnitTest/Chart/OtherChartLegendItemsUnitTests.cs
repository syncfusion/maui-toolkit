using Syncfusion.Maui.Toolkit.Charts;
using Syncfusion.Maui.Toolkit.Internals;
using Syncfusion.Maui.Toolkit.SunburstChart;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Reflection;

namespace Syncfusion.Maui.Toolkit.UnitTest.Charts
{
	public class OtherChartLegendItemsUnitTests : BaseUnitTest
	{
		static ObservableCollection<ILegendItem> GetSource(object area, string fieldName)
		{
			var field = area.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			Assert.NotNull(field);
			return Assert.IsType<ObservableCollection<ILegendItem>>(field.GetValue(area));
		}

		static void AssertWrapperIsReusedAndLive(IPlotArea area, ObservableCollection<ILegendItem> source)
		{
			var legendItems = area.LegendItems;

			for (int i = 0; i < 1000; i++)
			{
				Assert.Same(legendItems, area.LegendItems);
			}

			var actions = new List<NotifyCollectionChangedAction>();
			((INotifyCollectionChanged)legendItems).CollectionChanged += (sender, args) =>
			{
				Assert.Same(legendItems, sender);
				actions.Add(args.Action);
			};
			var item = new LegendItem();

			source.Add(item);
			Assert.Same(item, Assert.Single(legendItems));
			source.Clear();
			Assert.Empty(legendItems);
			Assert.Same(legendItems, area.LegendItems);
			Assert.Equal(new[] { NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Reset }, actions);
		}

		[Fact]
		public void PolarChartArea_LegendItems_ReturnsSameLiveWrapper()
		{
			var area = new PolarChartArea(new SfPolarChart());
			AssertWrapperIsReusedAndLive(area, GetSource(area, "_legendItems"));
			Assert.NotSame(area.LegendItems, new PolarChartArea(new SfPolarChart()).LegendItems);
		}

		[Fact]
		public void PyramidChartArea_LegendItems_ReturnsSameLiveWrapper()
		{
			var area = new PyramidChartArea(new SfPyramidChart());
			AssertWrapperIsReusedAndLive(area, GetSource(area, "_legendItems"));
			Assert.NotSame(area.LegendItems, new PyramidChartArea(new SfPyramidChart()).LegendItems);
		}

		[Fact]
		public void SunburstChartArea_LegendItems_ReturnsSameLiveWrapper()
		{
			var area = new SunburstChartArea(new SfSunburstChart());
			AssertWrapperIsReusedAndLive(area, GetSource(area, "legendItems"));
			Assert.NotSame(area.LegendItems, new SunburstChartArea(new SfSunburstChart()).LegendItems);
		}
	}
}
