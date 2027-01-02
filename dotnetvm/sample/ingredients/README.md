# Ingredients

A small web application that suggests ingredients, according to a diet, to what is still missing in the day, to the climate and to social considerations. Its page is in French, like its data.

```
dotnet run --project dotnetvm/Append -- dotnetvm/sample/ingredients/ingredients.ap
```

Then open http://localhost:8080/. The choices are kept in `profile.json`, beside the program.

| File | |
|---|---|
| `foods.ap` | reads the table and chooses the ingredients, with the diets |
| `needs.ap` | needs of the day, and what foods and supplements bring |
| `suggestions.ap` | calculates the scores |
| `pages.ap`, `style.css` | the page |
| `ingredients.ap` | the web server and the file of the person |
| `prepare.py` | makes `ciqual2025.csv` from the official table |

## Data

- **Composition**: Anses. 2025. Table de composition nutritionnelle des aliments Ciqual, https://doi.org/10.57745/RDMHWY, version of 2025-11-03, under the [Licence Ouverte](https://www.etalab.gouv.fr/licence-ouverte-open-licence/). Only some columns are kept, with their values unchanged.
- **Portions and foods that are hard to find**: rough lists in `foods.ap`, for the shops of metropolitan France. These foods are only suggested when the box is checked, but the search always finds them.
- **Calcium**: the body takes 5% of the calcium of spinach and 28% of the one of milk ([Heaney and others, 1988](https://pubmed.ncbi.nlm.nih.gov/3354496/)), so only 0.2 of it is counted. The same value is used for other plants with much oxalate (chard, sorrel, rhubarb, purslane...), but it is only a guess: for example, the calcium of rhubarb is [better absorbed](https://docs.lib.purdue.edu/dissertations/AAI9540294) than the one of spinach. All other foods count entirely, as the needs already suppose a usual absorption.
- **Need of calcium with only plants**: 525 mg, as vegans with at least this amount had no more fractures than other people ([Appleby and others, 2007](https://pubmed.ncbi.nlm.nih.gov/17299475/)). It is rather a minimum: in a longer study of the same people, the risk was higher for vegans even when taking calcium into account ([Tong and others, 2020](https://link.springer.com/article/10.1186/s12916-020-01815-3)).
- **Iron**: 1.8 times more is needed without meat or fish ([National Institutes of Health](https://ods.od.nih.gov/factsheets/Iron-HealthProfessional/)), so 0.55 of the iron of the other foods is counted. The vitamin C of a meal is only an advice, as its effect is much smaller on [several days](https://pubmed.ncbi.nlm.nih.gov/11124756/) than on a single meal.
- **Climate**: a rough value for each kind of food, not for each food.
- **Social**: a short list of products that are often concerned by forced labour or child labour in some countries. It is a reason to look at the origin, not a judgement on a product.

## Not done yet

- **Climate for each food**, with [Agribalyse](https://agribalyse.ademe.fr/) of ADEME, which uses the same codes as Ciqual
- **Social**: a list with its sources
- **Animals**: a weight for their suffering, according to how sentient they are and how many of them a portion needs, instead of only a diet
- **Exclusions**: choosing what is not eaten (red meat, fish, oysters, eggs, milk...), as four diets are too simple. A diet would only be a quick way to fill this choice.
- **Absorption**: zinc and phytates, and a choice of the need of calcium
- **Other foods**, with the tables of the USDA
- **Needs**: vitamins D2 and D3 separately, forms of vitamin A, absorption of B12 at each meal, age and sex
- **`prepare.py` in Append**: an XLSX file is an archive containing XML, and Append cannot read either of them

The needs are general reference values for an adult, and do not replace medical advice.
