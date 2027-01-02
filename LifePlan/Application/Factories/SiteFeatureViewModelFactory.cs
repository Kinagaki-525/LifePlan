using LifePlan.ViewModels.Shared;

namespace LifePlan.Application.Factories
{
    public static class SiteFeatureViewModelFactory
    {
        public static IReadOnlyList<SiteFeatureViewModel> Create(bool fpLinkAvailable)
        {
            return Array.AsReadOnly(new[]
            {
                new SiteFeatureViewModel
                {
                    Id = "life-plan",
                    Title = "ライフプランシミュレーション",
                    Description = "収入・支出・イベントを入力して将来を可視化",
                    ImagePath = "~/images/home/feature-life-plan.png",
                    Controller = "LifePlan",
                    Action = "Index",
                    IsAvailable = true
                },
                new SiteFeatureViewModel
                {
                    Id = "expense-check",
                    Title = "毎月の支出チェック",
                    Description = "毎月の収支を記録してムダを見つけよう",
                    ImagePath = "~/images/home/feature-expense.png"
                },
                new SiteFeatureViewModel
                {
                    Id = "housework",
                    Title = "家事分担管理シート",
                    Description = "家事の負担をふたりで公平に管理",
                    ImagePath = "~/images/home/feature-housework.png"
                },
                new SiteFeatureViewModel
                {
                    Id = "wedding",
                    Title = "結婚式準備リスト",
                    Description = "式場選びから当日までを漏れなく管理",
                    ImagePath = "~/images/home/feature-wedding.png"
                },
                new SiteFeatureViewModel
                {
                    Id = "articles",
                    Title = "お役立ち記事",
                    Description = "お金の知識をわかりやすく解説",
                    ImagePath = "~/images/home/feature-articles.png",
                    Controller = "Articles",
                    Action = "Index",
                    IsAvailable = true
                },
                new SiteFeatureViewModel
                {
                    Id = "fp-consultation",
                    Title = "FP相談",
                    Description = "お金のプロに相談できる",
                    ImagePath = "~/images/home/feature-fp.png",
                    Controller = fpLinkAvailable ? "Home" : null,
                    Action = fpLinkAvailable ? "Index" : null,
                    Fragment = fpLinkAvailable ? "fp-consultation" : null,
                    IsAvailable = fpLinkAvailable
                }
            });
        }
    }
}
