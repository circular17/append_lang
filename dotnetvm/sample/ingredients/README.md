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
- **Climate**: a rough value for each kind of food, not for each food.
- **Social**: a short list of products that are often concerned by forced labour or child labour in some countries. It is a reason to look at the origin, not a judgement on a product.

## Not done yet

- **Climate for each food**, with [Agribalyse](https://agribalyse.ademe.fr/) of ADEME, which uses the same codes as Ciqual
- **Social**: a list with its sources
- **Animals**: a weight for their suffering, according to how sentient they are and how many of them a portion needs, instead of only a diet
- **Exclusions**: choosing what is not eaten (red meat, fish, oysters, eggs, milk...), as four diets are too simple. A diet would only be a quick way to fill this choice.
- **Other foods**, with the tables of the USDA
- **Needs**: vitamins D2 and D3 separately, forms of vitamin A, absorption of B12 at each meal, age and sex
- **`prepare.py` in Append**: an XLSX file is an archive containing XML, and Append cannot read either of them

The needs are general reference values for an adult, and do not replace medical advice.
