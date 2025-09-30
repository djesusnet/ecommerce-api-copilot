using Raven.Client.Documents;
using Raven.Client.Documents.Conventions;
using Raven.Client.Http;

namespace EcommerceAPI.Configuration;

public static class RavenDbConfiguration
{
    public static IDocumentStore CreateDocumentStore(string[] urls, string databaseName)
    {
        var store = new DocumentStore
        {
            Urls = urls,
            Database = databaseName,
            Conventions =
            {
                FindCollectionName = type =>
                {
                    if (type == typeof(Models.Product))
                        return "Products";
                    if (type == typeof(Models.Category))
                        return "Categories";
                    if (type == typeof(Models.Customer))
                        return "Customers";
                    if (type == typeof(Models.Order))
                        return "Orders";
                    if (type == typeof(Models.ShoppingCart))
                        return "ShoppingCarts";
                    
                    return DocumentConventions.DefaultGetCollectionName(type);
                }
            }
        };

        store.Initialize();

        return store;
    }
}